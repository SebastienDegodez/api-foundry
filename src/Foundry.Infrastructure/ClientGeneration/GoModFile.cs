using System.Text.RegularExpressions;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IGoModulesGateway"/>: the <c>module</c> line of the <c>go.mod</c> at the root of the repository at
/// <paramref name="repository"/>, quoted or not, alone or in a block, a comment after it left out. A path Go would refuse names no module.
/// </summary>
internal sealed partial class GoModFile(string repository) : IGoModulesGateway
{
    public async Task<GoModule?> ModuleAsync(CancellationToken cancellationToken)
    {
        var file = Path.Combine(repository, "go.mod");
        return File.Exists(file) ? ModuleIn(await File.ReadAllTextAsync(file, cancellationToken)) : null;
    }

    private static GoModule? ModuleIn(string text)
    {
        var line = ModuleLine().Match(text);
        try
        {
            return line.Success ? new GoModule(line.Groups["path"].Value) : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    [GeneratedRegex("""^[ \t]*module(?:[ \t]+|[ \t]*\(\s*)(?<quote>["`]?)(?<path>[^\s"`()]+)\k<quote>[ \t]*(//.*)?\r?$""", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex ModuleLine();
}
