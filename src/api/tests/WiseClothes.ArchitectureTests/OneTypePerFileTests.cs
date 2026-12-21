using System.Text.RegularExpressions;

namespace WiseClothes.ArchitectureTests;

/// <summary>
/// Enforces the repo convention "one type per file": every top-level type
/// declaration in a hand-written source file must be named after that file
/// (Foo in Foo.cs). EF Core migrations are generated and exempt; Program.cs
/// holds top-level statements only, and ProgramDeclaration.cs exposes the
/// generated Program class, so Program files are exempt too.
/// </summary>
public sealed class OneTypePerFileTests
{
    private static readonly Regex TypeDeclaration = new Regex(
        @"^(?:public|internal|private|protected)?\s*(?:static\s+|sealed\s+|abstract\s+|partial\s+|readonly\s+|record\s+|ref\s+)*(?:class|interface|enum|struct|record)\s+([A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Multiline | RegexOptions.Compiled);

    /// <summary>Every type matches its file name across all API source projects.</summary>
    [Fact]
    public void EveryTypeLivesInItsOwnFile()
    {
        string apiRoot = FindApiRoot();
        List<string> violations = new List<string>();
        foreach (string project in new[] { "WiseClothes.Api", "WiseClothes.Application", "WiseClothes.Domain", "WiseClothes.Infrastructure" })
        {
            foreach (string file in Directory.EnumerateFiles(Path.Combine(apiRoot, "src", project), "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains(Path.Combine("obj", string.Empty), StringComparison.OrdinalIgnoreCase)
                    || file.Contains(Path.Combine("bin", string.Empty), StringComparison.OrdinalIgnoreCase)
                    || file.Contains(Path.Combine("Migrations", string.Empty), StringComparison.OrdinalIgnoreCase)
                    || Path.GetFileNameWithoutExtension(file).StartsWith("Program", StringComparison.Ordinal))
                {
                    continue;
                }

                string fileName = Path.GetFileNameWithoutExtension(file);
                foreach (Match match in TypeDeclaration.Matches(File.ReadAllText(file)))
                {
                    string typeName = match.Groups[1].Value;
                    // Generic types are declared as Foo<T>; the match stops at Foo.
                    if (!string.Equals(typeName, fileName, StringComparison.Ordinal))
                    {
                        violations.Add($"{Path.GetFileName(file)} declares {typeName}");
                    }
                }
            }
        }

        Assert.True(violations.Count == 0, "Types outside their own file: " + string.Join("; ", violations));
    }

    /// <summary>Walks up from the test binaries to the folder holding WiseClothes.slnx.</summary>
    /// <returns>Absolute path of src/api.</returns>
    private static string FindApiRoot()
    {
        DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "WiseClothes.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate src/api (WiseClothes.slnx) from the test output directory.");
    }
}
