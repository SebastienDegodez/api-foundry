using Foundry.Application.TeamSpace;
using Foundry.UnitTest.TeamSpace;
using Foundry.Application.Design;
using Foundry.Infrastructure.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.AiGapFilling;

namespace Foundry.UnitTest.AiProviderAdministration;

/// <summary>
/// The engines a team space is offered (E4.5, story #57 AC-02): those the instance enables for it, and its choice only when
/// it is one of them.
/// </summary>
public sealed class ListAiEnginesTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly AiProvider Openai = new("openai");

    private readonly SimulatedAiEngine engine = new();
    private readonly InMemoryTeamAiChoices choices = new();
    private readonly ListAiEnginesUseCase useCase;

    public ListAiEnginesTests()
    {
        useCase = new ListAiEnginesUseCase(engine, new TeamAiChoices(new TeamSpaceSettings(new InMemoryTeamFolder(), choices)), SignedInUser.MemberOf(Payments.Value, Claims.Value));
    }

    [Fact]
    public async Task ASpaceSeesItsChoiceWhenTheInstanceEnablesItForThatSpace()
    {
        engine.Enable(Copilot, "gpt-4.1");
        engine.Enable(Openai, "gpt-4o-mini", EnabledSpaces.Only([Payments]));
        choices.Choose(Payments, Openai);
        choices.Choose(Claims, Openai);

        var payments = await useCase.ListAsync(Payments, TestContext.Current.CancellationToken);
        var claims = await useCase.ListAsync(Claims, TestContext.Current.CancellationToken);

        Assert.Equal(Openai, payments.Chosen);
        Assert.Equal([Copilot, Openai], payments.Engines.Select(enabled => enabled.Provider).ToList());
        Assert.Null(claims.Chosen);
        Assert.Equal([Copilot], claims.Engines.Select(enabled => enabled.Provider).ToList());
    }
}
