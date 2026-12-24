using System.Globalization;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Reqnroll;

// Bindings of space-roles.feature: the roles of the groups in a team space at the use-case level (A2.2, principle 7). Thomas
// administers the instance; the decisions are kept in the real file journal, in a temporary directory.
namespace Foundry.UnitTest.SpaceRoles;

[Binding]
[Scope(Tag = "space-roles")]
public sealed class SpaceRolesSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string NoRole = "aucun";

    private static readonly Dictionary<SpaceRole, string> French = new()
    {
        [SpaceRole.Reader] = "Lecteur",
        [SpaceRole.Contributor] = "Contributeur",
        [SpaceRole.Administrator] = "Administrateur d'espace",
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-space-roles-").FullName;
    private readonly PassTime clock = new();
    private readonly FileRoleJournal journal;
    private ConfiguredTeamBindings bindings = ConfiguredTeamBindings.Of(null, null);
    private SignedInUser thomas = SignedInUser.Administrator();
    private TeamSpacesViewModel? spaces;
    private SpaceRolesViewModel? shown;
    private Exception? refusal;

    public SpaceRolesSteps()
    {
        journal = new FileRoleJournal(directory);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [StepDefinition(@"^(?:que )?Thomas, administrateur, (?:nomme|a nommé) (?:le groupe )?(\S+) (Lecteur|Contributeur|Administrateur d'espace) de (\S+) le (\S+)$")]
    public Task Give(string group, string role, string space, string day) => DecideAsync(group, RoleNamed(role), space, day);

    [When(@"^Thomas, administrateur, retire son rôle (?:au groupe|à) (\S+) dans (\S+) le (\S+)$")]
    public Task Withdraw(string group, string space, string day) => DecideAsync(group, null, space, day);

    [When(@"^Thomas, administrateur, ouvre les rôles de (\S+)$")]
    public Task Open(string space) => ShowAsync(space);

    [When(@"^Karim, membre de payments-team, tente de nommer (?:le groupe )?(\S+) (Lecteur|Contributeur|Administrateur d'espace) de (\S+)$")]
    public async Task TryToGive(string group, string role, string space) => refusal = await Record.ExceptionAsync(() =>
        new DecideSpaceRoleUseCase(journal, clock, Karim()).HandleAsync(CommandOf("Karim", group, RoleNamed(role), space), Token));

    [When(@"^Karim, membre de payments-team, tente d'ouvrir les rôles de (\S+)$")]
    public async Task TryToOpen(string space) => refusal = await Record.ExceptionAsync(() =>
        new ListSpaceRolesUseCase(journal, Karim()).HandleAsync(new ListSpaceRolesQuery(new TeamSpaceId(space)), Token));

    [Given(@"^(?:que )?l'instance lie des dépôts à (\S+) et à (\S+)$")]
    public void Bound(string first, string second) =>
        bindings = ConfiguredTeamBindings.Of($"{first}=acme/{first},{second}=acme/{second}", $"{first}=acme/*");

    [Given(@"^(?:que )?Thomas est aussi membre de (\S+)$")]
    public void MemberToo(string space) => thomas = SignedInUser.AdministratorAndMemberOf(space);

    [When(@"^Thomas, administrateur, ouvre la liste des espaces$")]
    public async Task OpenSpaces() => spaces = await SpacesFor(thomas);

    [When(@"^Karim, membre de payments-team, tente d'ouvrir la liste des espaces$")]
    public async Task TryToOpenSpaces() => refusal = await Record.ExceptionAsync(() => SpacesFor(Karim()));

    [Then(@"^les espaces proposés sont « (.+) »$")]
    public void SpacesAre(string expected) => Assert.Equal(expected, string.Join(", ", spaces!.Spaces));

    [Then(@"^les rôles affichés sont « (.+) »$")]
    public void RolesAre(string expected) =>
        Assert.Equal(expected, string.Join(", ", shown!.Roles.Select(given => $"{given.Name} : {French[given.Role]}")));

    [Then(@"^aucun rôle n'est affiché$")]
    public void NoRoleShown() => Assert.Empty(shown!.Roles);

    [Then(@"^le journal des rôles de (\S+) est vide$")]
    public async Task JournalIsEmpty(string space)
    {
        await ShowAsync(space);
        Assert.Empty(shown!.Decisions);
    }

    [Then(@"^le journal des rôles de (\S+) affiche « (.+) »$")]
    public void JournalShows(string space, string expected)
    {
        Assert.Equal(space, shown!.Space);
        var last = shown.Decisions[0];
        Assert.Equal(expected, $"{last.Person} · {last.At.ToString(Day, CultureInfo.InvariantCulture)} · {last.Name} : {TextOf(last.From)} → {TextOf(last.To)}");
    }

    [Then(@"^une personne des groupes « (.+) » est (.+) de (\S+)$")]
    public async Task StrongestRole(string groups, string role, string space)
    {
        var roles = await journal.ReadAsync(new TeamSpaceId(space), Token);
        var strongest = roles.StrongestOf(groups.Split(", ").Select(HolderNamed));
        Assert.Equal(role, strongest is { } held ? French[held] : "sans rôle");
    }

    [Then(@"^la demande est refusée car réservée à un administrateur$")]
    public void Refused() => Assert.IsType<NotAnAdministratorException>(refusal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SignedInUser Karim() => SignedInUser.MemberOf("payments-team");

    /// <summary>A person when the text is an address, a group otherwise.</summary>
    private static RoleHolder HolderNamed(string text) => (RoleHolder?)PersonEmail.Named(text) ?? GroupName.Named(text)!;

    private static SpaceRole RoleNamed(string name) => French.Single(role => role.Value == name).Key;

    private static string TextOf(SpaceRole? role) => role is { } held ? French[held] : NoRole;

    private static DecideSpaceRoleCommand CommandOf(string person, string group, SpaceRole? role, string space) =>
        new(new RoleDecisionId(Guid.NewGuid()), new TeamSpaceId(space), new RoleChoice(HolderNamed(group), role), person);

    private async Task DecideAsync(string group, SpaceRole? role, string space, string day)
    {
        clock.Now = new DateTimeOffset(DateOnly.ParseExact(day, Day, CultureInfo.InvariantCulture), new TimeOnly(9, 0), TimeSpan.Zero);
        await new DecideSpaceRoleUseCase(journal, clock, SignedInUser.Administrator()).HandleAsync(CommandOf("Thomas", group, role, space), Token);
        await ShowAsync(space);
    }

    private Task<TeamSpacesViewModel> SpacesFor(SignedInUser user) => new ListTeamSpacesUseCase(journal, new BoundTeamSpaces(bindings), user).HandleAsync(Token);

    private async Task ShowAsync(string space) =>
        shown = await new ListSpaceRolesUseCase(journal, SignedInUser.Administrator()).HandleAsync(new ListSpaceRolesQuery(new TeamSpaceId(space)), Token);
}
