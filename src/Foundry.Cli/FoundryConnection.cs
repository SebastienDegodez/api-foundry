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
    /// <summary>
    /// The instance the commands that tell every refusal in their report ask, in the language of the person; whatever prevents the
    /// connection stops them before anything is sent (a token with a control character).
    /// </summary>
    public static FoundryInstance Connected(CliEnvironment environment, CommandModel model, ArgumentScan scan, CommandFiles files)
    {
        try
        {
            return Of(environment, model, scan, environment.Language(null), files);
        }
        catch (Exception refusal) when (refusal is not UsageRefusedException)
        {
            throw new UsageRefusedException("call.connection", refusal.Message);
        }
    }

    /// <summary>
    /// The instance that says where a secret of the person goes (FR-502): asked over https alone, or on the loopback interface,
    /// token or not, as anyone on the way of a plain HTTP exchange could answer another address.
    /// </summary>
    public static FoundryInstance Secured(CliEnvironment environment, CommandModel model, ArgumentScan scan, CommandFiles files)
    {
        var address = environment.Value(scan.Value(model.FoundryUrl), "FOUNDRY_URL");
        return address is null || DesignModule.HttpAddressPartsOf(address) is null || FoundryInstance.IsSecure(address)
            ? Connected(environment, model, scan, files)
            : throw new UsageRefusedException("call.recetteInstanceInsecure", address);
    }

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
