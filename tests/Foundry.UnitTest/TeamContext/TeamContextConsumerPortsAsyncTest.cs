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
        Assert.Equal([new AlgorithmName("pairwise")], read.Disabled.Names);
        Assert.Equal(read.Seed, (await generation.IfSeededAsync(Payments, Token))!.Seed);
        Assert.Equal([new AlgorithmName("pairwise")], (await disabled.OfAsync(Payments, Token)).Names);
        Assert.Equal(new AiProvider("openai"), (await choices.OfAsync(Payments, Token)).Provider);
    }

    [Fact]
    public async Task The_automatic_acceptance_is_read_asynchronously_from_the_configuration()
    {
        Write("autoAccept: true\nautoMerge: true\nconfidenceThreshold: 0.9\n");
        var query = new RetrieveAutomaticAcceptanceQuery(Payments);
        var acceptance = new RetrieveAutomaticAcceptanceUseCase(new FileSystemTeamFolder(directory));

        var setting = await acceptance.HandleAsync(query, Token);

        Assert.Equal((true, true, 0.9m, true), (setting.Allowed, setting.MergeAllowed, setting.Threshold.Threshold.Value, setting.Threshold.Valid));
    }

    [Theory]
    [InlineData("", 0.80, true)]
    [InlineData("confidenceThreshold: 0.9\n", 0.90, true)]
    [InlineData("confidenceThreshold: not-a-number\n", 0.80, false)]
    public async Task The_confidence_threshold_is_read_asynchronously_from_the_configuration(string configuration, double expected, bool valid)
    {
        Write(configuration);
        var threshold = new RetrieveConfidenceThresholdUseCase(new FileSystemTeamFolder(directory));

        var setting = await threshold.RetrieveAsync(Payments, Token);

        Assert.Equal(((decimal)expected, valid), (setting.Threshold.Value, setting.Valid));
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

        Assert.False(threshold.Valid);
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
