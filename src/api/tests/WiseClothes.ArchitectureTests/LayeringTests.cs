using System.Reflection;
using NetArchTest.Rules;
using WiseClothes.Application;
using WiseClothes.Domain;
using WiseClothes.Infrastructure;

namespace WiseClothes.ArchitectureTests;

/// <summary>
/// Enforces the modular-monolith layering (ADR-0001): Api → Application →
/// Domain, with Infrastructure implementing Application ports and never
/// referenced by Application or Domain.
/// </summary>
public sealed class LayeringTests
{
    private static readonly Assembly DomainAssembly = typeof(User).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(MeterService).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(WiseClothesDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    /// <summary>Domain references no other WiseClothes assembly.</summary>
    [Fact]
    public void DomainDependsOnNothing()
    {
        TestResult result = Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOn(ApplicationAssembly.GetName().Name)
            .GetResult();
        Assert.True(result.IsSuccessful, Offenders(result));

        TestResult infra = Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOn(InfrastructureAssembly.GetName().Name)
            .GetResult();
        Assert.True(infra.IsSuccessful, Offenders(infra));

        TestResult api = Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOn(ApiAssembly.GetName().Name)
            .GetResult();
        Assert.True(api.IsSuccessful, Offenders(api));
    }

    /// <summary>Application does not depend on Infrastructure or Api.</summary>
    [Fact]
    public void ApplicationDoesNotDependOnOuterLayers()
    {
        TestResult infra = Types.InAssembly(ApplicationAssembly)
            .Should()
            .NotHaveDependencyOn(InfrastructureAssembly.GetName().Name)
            .GetResult();
        Assert.True(infra.IsSuccessful, Offenders(infra));

        TestResult api = Types.InAssembly(ApplicationAssembly)
            .Should()
            .NotHaveDependencyOn(ApiAssembly.GetName().Name)
            .GetResult();
        Assert.True(api.IsSuccessful, Offenders(api));
    }

    /// <summary>Infrastructure never depends on the Api host.</summary>
    [Fact]
    public void InfrastructureDoesNotDependOnApi()
    {
        TestResult result = Types.InAssembly(InfrastructureAssembly)
            .Should()
            .NotHaveDependencyOn(ApiAssembly.GetName().Name)
            .GetResult();
        Assert.True(result.IsSuccessful, Offenders(result));
    }

    /// <summary>All four layers hold types (guards against silent project removal).</summary>
    [Fact]
    public void AllLayersArePresent()
    {
        Assert.NotEmpty(DomainAssembly.GetTypes());
        Assert.NotEmpty(ApplicationAssembly.GetTypes());
        Assert.NotEmpty(InfrastructureAssembly.GetTypes());
        Assert.NotEmpty(ApiAssembly.GetTypes());
    }

    /// <summary>Each layer's types stay in its own namespace (no cross-layer leakage).</summary>
    /// <param name="layer">Layer label.</param>
    /// <param name="expectedNamespace">Expected namespace prefix.</param>
    [Theory]
    [InlineData("Domain", "WiseClothes.Domain")]
    [InlineData("Application", "WiseClothes.Application")]
    [InlineData("Infrastructure", "WiseClothes.Infrastructure")]
    public void TypesLiveInTheirLayerNamespace(string layer, string expectedNamespace)
    {
        Assembly assembly = layer switch
        {
            "Domain" => DomainAssembly,
            "Application" => ApplicationAssembly,
            _ => InfrastructureAssembly,
        };
        List<string> offenders = assembly.GetTypes()
            .Where(t => t.Namespace is not null && !t.Namespace.StartsWith(expectedNamespace, StringComparison.Ordinal))
            .Select(t => t.FullName ?? t.Name)
            .ToList();
        Assert.True(offenders.Count == 0, $"{layer} types outside {expectedNamespace}: {string.Join(", ", offenders)}");
    }

    private static string Offenders(TestResult result) =>
        "Layering violations: " + string.Join(", ", result.FailingTypeNames ?? Enumerable.Empty<string>());
}
