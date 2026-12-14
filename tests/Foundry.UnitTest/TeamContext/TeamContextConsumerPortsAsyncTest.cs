using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The asynchronous twins of the ports Test design and Proposal read Team context through, and of the two Team context
/// queries behind Proposal's ports (E1.7, E1.12, E1.13, E4.3, E4.5, E5.3), answer as the synchronous members do. Real
/// temporary files, no double.
/// </summary>
public sealed class TeamContextConsumerPortsAsyncTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task Test_design_reads_the_settings_the_algorithms_and_the_AI_choice_of_Team_context_asynchronously()
    {
        Write("seed: 4211\nai: openai\ndisabledAlgorithms: [pairwise]\n");
        var folder = new FileSystemTeamFolder(directory);
        var settings = new TeamSpaceSettings(folder, folder);
        var generation = new TeamGenerationSettings(settings);
        var disabled = new TeamDisabledAlgorithms(settings);
        var choices = new TeamAiChoices(settings);

        var read = await generation.OfAsync(Payments, Token);
        Assert.Equal(generation.Of(Payments) with { Disabled = read.Disabled }, read);
        Assert.Equal(generation.Of(Payments).Disabled.Names, read.Disabled.Names);
        Assert.Equal(generation.IfSeeded(Payments)!.Seed, (await generation.IfSeededAsync(Payments, Token))!.Seed);
        Assert.Equal(disabled.Of(Payments).Names, (await disabled.OfAsync(Payments, Token)).Names);
        Assert.Equal(choices.Of(Payments), await choices.OfAsync(Payments, Token));
    }

    [Fact]
    public async Task The_automatic_acceptance_read_asynchronously_is_the_one_read_synchronously()
    {
        Write("autoAccept: true\nautoMerge: true\nconfidenceThreshold: 0.9\n");
        var query = new RetrieveAutomaticAcceptanceQuery(Payments);
        var acceptance = new RetrieveAutomaticAcceptanceUseCase(new FileSystemTeamFolder(directory));

        Assert.Equal(acceptance.Handle(query), await acceptance.HandleAsync(query, Token));
    }

    [Theory]
    [InlineData("")]
    [InlineData("confidenceThreshold: 0.9\n")]
    [InlineData("confidenceThreshold: not-a-number\n")]
    public async Task The_confidence_threshold_read_asynchronously_is_the_one_read_synchronously(string configuration)
    {
        Write(configuration);
        var threshold = new RetrieveConfidenceThresholdUseCase(new FileSystemTeamFolder(directory));

        Assert.Equal(threshold.Retrieve(Payments), await threshold.RetrieveAsync(Payments, Token));
    }

    [Fact]
    public async Task A_configuration_that_cannot_be_read_gives_the_default_marked_not_valid_asynchronously()
    {
        Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry"));
        File.WriteAllBytes(Path.Combine(directory, "payments-team", ".foundry", "config.yaml"), [0xFF, 0xFE, 0xFD]);
        var files = new FileSystemTeamFolder(directory);

        var threshold = await new RetrieveConfidenceThresholdUseCase(files).RetrieveAsync(Payments, Token);
        var acceptance = await new RetrieveAutomaticAcceptanceUseCase(files)
            .HandleAsync(new RetrieveAutomaticAcceptanceQuery(Payments), Token);

        Assert.Equal(new RetrieveConfidenceThresholdUseCase(files).Retrieve(Payments), threshold);
        Assert.False(acceptance.Threshold.Valid);
    }

    [Fact]
    public async Task A_reader_that_holds_no_rule_allows_nothing_and_keeps_the_default_threshold_asynchronously()
    {
        Assert.Equal(AcceptanceSetting.Denied, await ITeamAcceptanceRules.Denied.OfAsync(Payments, Token));
        Assert.Equal(ReviewThreshold.Unset, await IConfidenceThresholds.Unset.OfAsync(Payments, Token));
    }

    private void Write(string configuration)
    {
        var folder = Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry")).FullName;
        File.WriteAllText(Path.Combine(folder, "config.yaml"), configuration);
    }
}
