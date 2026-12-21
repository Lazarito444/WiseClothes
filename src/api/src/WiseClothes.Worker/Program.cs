using WiseClothes.Infrastructure;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

string connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=wiseclothes;Username=wiseclothes;Password=wiseclothes_dev";
string? databaseProvider = builder.Configuration["Database:Provider"];
string storageRoot = builder.Configuration["Storage:RootPath"] ?? "data/uploads";
if (!Path.IsPathRooted(storageRoot))
{
    storageRoot = Path.Combine(builder.Environment.ContentRootPath, storageRoot);
}

string jwtSigningKey = builder.Configuration["Jwt:SigningKey"] ?? "wiseclothes-development-signing-key-change-me-32";
string jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "wiseclothes";
string jwtAudience = builder.Configuration["Jwt:Audience"] ?? "wiseclothes-clients";

builder.Services.AddWiseClothesInfrastructure(
    connectionString,
    databaseProvider,
    storageRoot,
    jwtSigningKey,
    jwtIssuer,
    jwtAudience,
    registerScanHostedService: true,
    storageProvider: builder.Configuration["Storage:Provider"],
    azureConnectionString: builder.Configuration["Storage:AzureConnectionString"],
    azureContainerName: builder.Configuration["Storage:AzureContainerName"]);

IHost host = builder.Build();
host.Run();
