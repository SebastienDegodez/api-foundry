using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The Python the CI of a Python SDK repository sets up (EP-007): a virtual environment of its own, made from the <c>python3</c> of the machine when it is
/// first asked for, out of the repository, where a step installs the client as it does on GitHub, and removed after.
/// </summary>
internal sealed class PythonOfTheCi : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-sdk-python-");

    /// <summary>Its programs, first of a PATH.</summary>
    public async Task<string> PathAsync(CancellationToken token)
    {
        var programs = Path.Combine(folder.FullName, "bin");
        if (!Directory.Exists(programs))
        {
            var made = await ProcessRun.Of("python3", ["-m", "venv", folder.FullName], folder.FullName, TimeSpan.FromMinutes(2), token);
            Assert.True(made.ExitCode == 0, made.Output);
        }

        return programs + ":";
    }

    public void Dispose() => folder.Delete(recursive: true);
}
