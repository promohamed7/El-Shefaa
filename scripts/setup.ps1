# Shefaa backend bootstrap. Run once from PowerShell in the repo root:
#   .\scripts\setup.ps1
# Requires the .NET 10 SDK (dotnet --version should print 10.x).
$ErrorActionPreference = "Stop"
Set-Location (Split-Path -Parent $PSScriptRoot)

# 1. Solution file (created only once).
if (-not (Test-Path "Shefaa.sln")) {
    dotnet new sln -n Shefaa
    if ($LASTEXITCODE -ne 0) { throw "Could not create Shefaa.sln" }
}

# 2. Add every project under src and tests to the solution.
$projectFiles = @(Get-ChildItem -Path src, tests -Recurse -Filter *.csproj | ForEach-Object { $_.FullName })
if ($projectFiles.Count -eq 0) { throw "No .csproj files found under src or tests." }
foreach ($project in $projectFiles) {
    dotnet sln Shefaa.sln add $project
    if ($LASTEXITCODE -ne 0) { throw "Could not add $project to the solution" }
}

# 3. NuGet packages (latest stable versions).
$packages = @(
    @("src/Shefaa.Core", "Microsoft.Extensions.Identity.Core"),
    @("src/Shefaa.Data", "Microsoft.EntityFrameworkCore.SqlServer"),
    @("src/Shefaa.Data", "Microsoft.AspNetCore.Identity.EntityFrameworkCore"),
    @("src/Shefaa.Services", "Microsoft.Extensions.Identity.Core"),
    @("src/Shefaa.Services", "Microsoft.EntityFrameworkCore"),
    @("src/Shefaa.Services", "System.IdentityModel.Tokens.Jwt"),
    @("src/Shefaa.Services", "Microsoft.Extensions.Options.ConfigurationExtensions"),
    @("src/Shefaa.API", "Microsoft.AspNetCore.Authentication.JwtBearer"),
    @("src/Shefaa.API", "Swashbuckle.AspNetCore"),
    @("src/Shefaa.API", "FluentValidation.DependencyInjectionExtensions"),
    @("src/Shefaa.API", "Serilog.AspNetCore"),
    @("src/Shefaa.API", "Serilog.Sinks.Console"),
    @("src/Shefaa.API", "Microsoft.EntityFrameworkCore.Design"),
    @("tests/Shefaa.Tests", "Microsoft.NET.Test.Sdk"),
    @("tests/Shefaa.Tests", "xunit"),
    @("tests/Shefaa.Tests", "xunit.runner.visualstudio"),
    @("tests/Shefaa.Tests", "NSubstitute"),
    @("tests/Shefaa.Tests", "Microsoft.EntityFrameworkCore.Sqlite")
)
foreach ($pkg in $packages) {
    dotnet add $pkg[0] package $pkg[1]
    if ($LASTEXITCODE -ne 0) { throw "Could not add package $($pkg[1]) to $($pkg[0])" }
}

# 4. Project references.
$references = @(
    @("src/Shefaa.Data", @("src/Shefaa.Core")),
    @("src/Shefaa.Services", @("src/Shefaa.Core")),
    @("src/Shefaa.API", @("src/Shefaa.Core", "src/Shefaa.Data", "src/Shefaa.Services")),
    @("tests/Shefaa.Tests", @("src/Shefaa.Core", "src/Shefaa.Data", "src/Shefaa.Services"))
)
foreach ($ref in $references) {
    dotnet add $ref[0] reference @($ref[1])
    if ($LASTEXITCODE -ne 0) { throw "Could not add references to $($ref[0])" }
}

# 5. Build the whole solution.
dotnet build Shefaa.sln
if ($LASTEXITCODE -ne 0) { throw "Build failed. Copy the first error lines and send them." }

Write-Host ""
Write-Host "Setup complete. Next: follow the 'Manual steps' section of README.md (secrets, migration, run)."
