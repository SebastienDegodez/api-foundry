using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Toolkit.Settings;

namespace Foundry.Api.TeamSpace;

/// <summary>
/// The caller's team space (§11 Isolation): its settings and dictionaries (<c>GET /api/team-space</c>,
/// <c>GET /api/team-space/dictionaries</c>) and its first launch (E5.6, <c>/api/team-space/setup</c>): read it, count the
/// contract files of a repository on its branch <c>main</c>, record the choices under the caller's name. Without
/// <c>foundry.github-app.install-url</c>, the page answers no installation link. Translates the request into the domain's
/// values; the rules live in the use cases.
/// </summary>
internal static class TeamSpaceEndpoints
{
    private const string Main = "main";

    public static RouteGroupBuilder MapTeamSpace(this RouteGroupBuilder api, IConfiguration configuration)
    {
        var installation = FoundrySettings.Text(configuration, "foundry.github-app.install-url") is { } url && !string.IsNullOrWhiteSpace(url) ? url : null;
        var space = api.MapGroup("/team-space");
        space.MapGet("", (HttpContext context, CallerTeamSpace caller, RetrieveTeamSettingsUseCase settings, CancellationToken cancellation) =>
            settings.RetrieveAsync(caller.Of(context), cancellation));
        space.MapGet("/dictionaries", (HttpContext context, CallerTeamSpace caller, ListDictionariesUseCase dictionaries, CancellationToken cancellation) =>
            dictionaries.ListAsync(caller.Of(context), cancellation));
        space.MapGet("/setup", async (HttpContext context, CallerTeamSpace caller, RetrieveTeamSetupUseCase setup, CancellationToken cancellation) =>
            SetupPage.Of(await setup.RetrieveAsync(caller.Of(context), cancellation), installation));
        // The answer is a read after the write: a concurrent write, or a team folder whose configuration cannot be read, shows what the read finds.
        space.MapPut("/setup", async (HttpContext context, CallerTeamSpace caller, SetUpTeamSpaceUseCase setUp, RetrieveTeamSetupUseCase setup, SetupChoices? choices, IHostApplicationLifetime lifetime) =>
        {
            var teamSpace = caller.Of(context);
            await setUp.SetUpAsync(SetUp(teamSpace, context, choices ?? new SetupChoices(null, null, null, null, null)), lifetime.ApplicationStopping);
            return SetupPage.Of(await setup.RetrieveAsync(teamSpace, context.RequestAborted), installation);
        });
        space.MapGet("/setup/contracts", async (HttpContext context, CallerTeamSpace caller, FindRepositoryContractsUseCase find, string? forge, string? repository, string? files) =>
            await find.FindAsync(new FindRepositoryContractsQuery(caller.Of(context), Branch(forge, repository), new ContractFilePattern(MalformedRequestException.Required(files, "files"))), context.RequestAborted));
        return api;
    }

    private static SetUpTeamSpaceCommand SetUp(TeamSpaceId teamSpace, HttpContext context, SetupChoices chosen)
    {
        MalformedRequestException.RequireGiven(("repository", chosen.Repository), ("contractFiles", chosen.ContractFiles), ("delivery", chosen.Delivery));
        var contracts = new ContractSource(new RepositoryName(SetupChoices.ForgeNamed(chosen.Forge), chosen.Repository!), new ContractFilePattern(chosen.ContractFiles));
        var delivery = new DeliveryPlan(DeliveryChannel.Named(chosen.Delivery!),
            chosen.Microcks is { } microcks ? MicrocksLink.Of(microcks.Address!, microcks.ServiceAccount!) : null);
        return new SetUpTeamSpaceCommand(teamSpace, new SetupAuthor(context.User.Identity?.Name), new TeamSetup(contracts, delivery));
    }

    private static RepositoryBranch Branch(string? forge, string? repository) =>
        new(new RepositoryName(SetupChoices.ForgeNamed(forge), MalformedRequestException.Required(repository, "repository")), new BranchName(Main));
}
