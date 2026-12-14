namespace Foundry.Application.Design;

/// <summary>
/// Port: the one interface of every AI engine (E4.5): the engines the instance enables, and the answer of one provider
/// about the gaps of a generation. An engine the instance does not enable, a failure, a timeout or an answer that is not
/// one JSON object answers none. Its answers are untrusted: the domain checks each against its field's schema.
/// </summary>
public interface IAiEngineGateway
{
    IReadOnlyList<EnabledEngine> Enabled();

    AiAnswer? Fill(AiQuestion question);

    /// <summary>The async twin of <see cref="Fill"/>: the same answer, asked without blocking; cancelled by the caller's token.</summary>
    ValueTask<AiAnswer?> FillAsync(AiQuestion question, CancellationToken cancellationToken);
}
