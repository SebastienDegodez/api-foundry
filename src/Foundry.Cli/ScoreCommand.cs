using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Security;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry score &lt;contract&gt; [--json]</c> (#1007): the points of a contract file for the agents and for the humans, and what
/// to correct in it to earn more, by the grid of every Foundry, without an instance and before any import; nothing is kept. It
/// prints lines (<see cref="ScoreLines"/>) or, with <c>--json</c>, one document (<see cref="ScoreReport"/>). The points inform: the
/// exit code is 0 however few they are, <see cref="ExitCode.Impossible"/> for a contract that cannot be read.
/// </summary>
internal sealed class ScoreCommand(TextWriter output, CliEnvironment environment, string workingDirectory, CommandModel model, ArgumentScan scan) : ICommandRun
{
    /// <summary>Whom the command line scores for: the person who holds the file, a member of no team of any instance.</summary>
    private static readonly TeamSpaceId Holder = new("command-line");

    private Language Language => environment.Language(scan.Value(model.ScoreLanguage));

    public MessageBundle Messages => MessageBundle.ForCommandLine(Language);

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var contract = await new FileContractSource(workingDirectory, scan.Argument!).ReadAsync(cancellation);
        var appraise = new AppraiseContractUseCase(ContractScoresModule.Readings(), UserAuthorizationModule.ContributorOf(Holder));
        var score = appraise.Handle(new AppraiseContractQuery(contract.Content), cancellation);
        await output.WriteAsync(scan.Flag(model.ScoreJson)
            ? ScoreReport.Of(score).Document()
            : string.Concat(new ScoreLines(Messages, MessageBundle.For(Language)).Of(score).Select(line => line + "\n")));
        return ExitCode.Valid;
    }
}
