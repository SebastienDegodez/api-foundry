using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="CallRecetteOperationQuery"/> (FR-502, NFR-04): finds the operation in the internal view of the catalogue
/// as a call on the mock does, and sends its request to the recette address the owner team declared, with the secret of the
/// person where the contract asks for it. Refused before anything is sent as a call on the mock is, and with
/// <see cref="WriteOnRecetteRefusedException"/> for an operation that is not a reading, with the refusals of
/// <see cref="DeclaredAccesses.First"/> when the command line cannot tell how to give the secret, and with
/// <see cref="RecetteNotDeclaredException"/> without an address. An answer that repeats a part of the secret is brought back
/// without its body, its media type nor its error, its status alone told (<see cref="CallNotice.AnswerWithheld"/>);
/// <see cref="RecetteUnreachableException"/> when the recette gives none.
/// </summary>
public sealed class CallRecetteOperationUseCase(
    ICallableOperationsGateway operations, IDeclaredRecettesGateway declared, ICallBodies bodies, IRecettesGateway recettes)
{
    private const int Unauthorized = 401;
    private const int Forbidden = 403;

    public async Task<CalledOperationViewModel> HandleAsync(CallRecetteOperationQuery query, CancellationToken cancellationToken)
    {
        var ((api, operation, arguments), secret) = query;
        var served = await operations.ServedAsync(api, operation, cancellationToken);
        served.Api.RequireOwner(api);
        served.Operation.RequireReading();
        var access = served.Accesses.First(api);
        var address = await declared.AddressOfAsync(api, cancellationToken) ?? throw new RecetteNotDeclaredException(api);
        var request = CallExchange.Of(served.Operation, arguments, bodies);
        var headers = new Dictionary<string, string>(request.Sent.Headers, StringComparer.OrdinalIgnoreCase) { [access.Header] = access.ValueFor(secret) };
        var answer = await recettes.SendAsync(request.Call.On(address), request.Sent with { Headers = headers }, cancellationToken);
        CallNotice[] refused = answer.Status is Unauthorized or Forbidden ? [CallNotice.AccessRefused] : [];
        return IsRepeated(secret, answer)
            ? new CalledOperationViewModel(served.Operation.OutcomeOf(answer.Status), new MockAnswerViewModel(answer.Status, string.Empty, string.Empty), null) { Notices = [.. refused, CallNotice.AnswerWithheld] }
            : CallExchange.Told(served.Operation, answer, bodies) with { Notices = refused };
    }

    private bool IsRepeated(RecetteSecret secret, MockAnswer answer) =>
        bodies.TextsOf(answer.Body).Append(answer.Body).Append(answer.MediaType).Any(secret.IsRepeatedIn);
}
