using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// A small .NET project that references the code Kiota generated in its folder and the packages the « SDK » tab lists
/// (EP-004-S02 AC-02, EP-004-S03): published in Native AOT for linux-x64 with every trimming and AOT warning an error, none
/// suppressed, into <c>out/</c>.
/// </summary>
internal static class AotClientProject
{
    private static readonly TimeSpan Publication = TimeSpan.FromMinutes(15);

    /// <summary>Writes the project <paramref name="name"/> with this program in <paramref name="directory"/>, then publishes it.</summary>
    public static async Task<ProcessRun> PublishAsync(string directory, string name, string program, CancellationToken token)
    {
        var packages = string.Concat(new PinnedKiota().PackagesOf(ClientLanguage.CSharp)
            .Select(package => $"    <PackageReference Include=\"{package.Name}\" Version=\"{package.Version}\" />\n"));
        await File.WriteAllTextAsync(Path.Combine(directory, name + ".csproj"), $$"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
                <Nullable>enable</Nullable>
                <ImplicitUsings>enable</ImplicitUsings>
                <PublishAot>true</PublishAot>
                <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                <IlcTreatWarningsAsErrors>true</IlcTreatWarningsAsErrors>
              </PropertyGroup>
              <ItemGroup>
            {{packages}}  </ItemGroup>
            </Project>
            """, token);
        await File.WriteAllTextAsync(Path.Combine(directory, "Program.cs"), program, token);
        return await ProcessRun.Of(
            Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            ["publish", name + ".csproj", "-c", "Release", "-r", "linux-x64", "-o", "out", "-nodeReuse:false"],
            directory,
            Publication,
            token);
    }

    /// <summary>The published executable of the project <paramref name="name"/>.</summary>
    public static string Executable(string directory, string name) => Path.Combine(directory, "out", name);
}
