using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.FoundryInstances;

namespace Foundry.Cli;

/// <summary>
/// The shared Foundry instance a command works on (E5.4): <c>--foundry-url</c>, else <c>FOUNDRY_URL</c>; the person's bearer
/// token in <c>FOUNDRY_TOKEN</c>, which never travels over plain HTTP outside the loopback interface; the team space and the
/// language the refusals come back in.
/// </summary>
internal static class FoundryConnection
{
    public static FoundryInstance Of(CliEnvironment environment, CommandModel model, ArgumentScan scan, Language language, CommandFiles files)
    {
        var address = environment.Value(scan.Value(model.FoundryUrl), "FOUNDRY_URL") ?? throw new UsageRefusedException("usage.foundry-url");
        var token = environment.Value(null, "FOUNDRY_TOKEN") is { } bearer && !string.IsNullOrWhiteSpace(bearer) ? bearer : null;
        if (DesignModule.HttpAddressPartsOf(address) is null)
        {
            throw new UsageRefusedException("usage.address", "--foundry-url", address);
        }
        try
        {
            return FoundryInstance.At(address, token, environment.Value(scan.Value(model.TeamSpaceId), "FOUNDRY_TEAM_SPACE"), language.Tag, files);
        }
        catch (ArgumentException)
        {
            throw new UsageRefusedException("usage.foundry-url-insecure", address);
        }
    }
}
