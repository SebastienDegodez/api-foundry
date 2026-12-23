using System.Diagnostics;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// A tool of the person's machine (Kiota, dotnet), run to its end within a time, its outputs read. It inherits the variables of
/// Foundry but the person's token: it is not passed to what a contract or a project makes these tools do.
/// </summary>
internal static class BoundedProcess
{
    /// <summary>The person's bearer token for the Foundry instance, which goes to that instance alone.</summary>
    public const string Token = "FOUNDRY_TOKEN";

    /// <summary>The exit code told for a tool that did not start or did not end in its time.</summary>
    public const int NotEnded = -1;

    private static readonly TimeSpan EndOnceKilled = TimeSpan.FromSeconds(10);

    /// <summary>The first of these files the folders of this PATH hold; none when none does.</summary>
    public static string? Find(string? path, params string[] names) =>
        (path ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .SelectMany(directory => names.Select(name => Path.Combine(directory, name)))
            .FirstOrDefault(File.Exists);

    /// <summary>
    /// Runs it in this folder, with these variables added. At the end of its time, or when the person interrupts, it is killed
    /// with every process it started, and ended before this answers: it writes nothing more after.
    /// </summary>
    public static async Task<Ended> RunAsync(string tool, IEnumerable<string> arguments, string directory, IReadOnlyDictionary<string, string> variables, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(tool)
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.Environment.Remove(Token);
        variables.ToList().ForEach(variable => start.Environment[variable.Key] = variable.Value);
        arguments.ToList().ForEach(start.ArgumentList.Add);
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bounded.CancelAfter(timeout);
        using var process = Process.Start(start);
        if (process is null)
        {
            return new Ended(NotEnded, tool);
        }
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(bounded.Token);
            var errors = process.StandardError.ReadToEndAsync(bounded.Token);
            await process.WaitForExitAsync(bounded.Token);
            return new Ended(process.ExitCode, await output + await errors);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            process.WaitForExit(EndOnceKilled);
            cancellationToken.ThrowIfCancellationRequested();
            return new Ended(NotEnded, Path.GetFileNameWithoutExtension(tool) + " did not end within " + timeout);
        }
    }

    /// <summary>How it ended: its exit code, and what it wrote, its standard output then its error output.</summary>
    internal sealed record Ended(int ExitCode, string Output);
}
