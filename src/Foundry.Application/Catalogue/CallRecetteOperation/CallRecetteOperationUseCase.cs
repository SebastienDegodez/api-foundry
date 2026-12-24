using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="CallRecetteOperationQuery"/> (FR-502, NFR-04): finds the operation in the internal view of the catalogue
/// as a call on the mock does, and sends its request to the recette address the owner team declared, with the secret of the
/// person where the contract asks for it. Refused before anything is sent as a call on the mock is, and, in this order, with
/// <see cref="WriteOnRecetteRefusedException"/> for an operation that writes when the person did not allow it (FR-506), with
/// <see cref="RecetteSecretRefusedException"/> without a secret that can be sent, with the refusals of
/// <see cref="DeclaredAccesses.First"/> when the command line cannot tell how to give the secret, and with
/// <see cref="RecetteNotDeclaredException"/> without an address, and with <see cref="RecetteSecretSharedException"/> when another
/// API the person sees reads its secret from the same variable. What repeats a part of the secret in the answer is replaced by a
/// mark, and an answer that cannot be read whole is brought back without its body (<see cref="CheckedAnswer"/>);
/// <see cref="RecetteUnreachableException"/> when the recette gives none, <see cref="RecetteWriteUnconfirmedException"/> when it
/// may have received a write; nothing is sent twice.
/// </summary>
public sealed class CallRecetteOperationUseCase(
    ICallableOperationsGateway operations, IDeclaredRecettesGateway declared, IDiscoverableApisGateway catalogue, ICallBodies bodies, IRecettesGateway recettes)
{
    private const int Unauthorized = 401;
    private const int Forbidden = 403;

    public async Task<CalledOperationViewModel> HandleAsync(CallRecetteOperationQuery query, CancellationToken cancellationToken)
    {
        var ((api, operation, arguments), offered, allowWrite) = query;
        var served = await operations.ServedAsync(api, operation, cancellationToken);
        served.Api.RequireOwner(api);
        served.Operation.RequireWriteAllowed(allowWrite);
        var secret = offered.Usable();
        var access = served.Accesses.First(api);
        var address = await declared.AddressOfAsync(api, cancellationToken) ?? throw new RecetteNotDeclaredException(api);
        RecetteSecretVariable.Require(api, (await catalogue.ServedAsync(CatalogueScopeChoice.All, cancellationToken)).Apis.Select(seen => seen.Api.Name));
        var request = CallExchange.Of(served.Operation, arguments, bodies);
        var headers = new Dictionary<string, string>(request.Sent.Headers, StringComparer.OrdinalIgnoreCase) { [access.Header] = access.ValueFor(secret) };
        var answer = await AnswerAsync(served.Operation, request.Call.On(address), request.Sent with { Headers = headers }, cancellationToken);
        var kept = CheckedAnswer.Of(secret, answer, bodies);
        CallNotice[] refused = answer.Status is Unauthorized or Forbidden ? [CallNotice.AccessRefused] : [];
        var told = CallExchange.Told(served.Operation, kept.Answer, bodies);
        return told with { Error = kept.HasBody ? told.Error : null, Notices = [.. refused, .. kept.Notices] };
    }

    /// <summary>The answer of the recette, asked once; a write that may have arrived is never told as if nothing had happened.</summary>
    private async Task<MockAnswer> AnswerAsync(CallableOperation operation, RecetteCall call, MockRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await recettes.SendAsync(call, request, cancellationToken);
        }
        catch (RecetteUnreachableException silent) when (silent.MayHaveArrived && operation.Name.Writes())
        {
            throw new RecetteWriteUnconfirmedException(silent.Failure);
        }
        catch (OperationCanceledException) when (operation.Name.Writes())
        {
            throw new RecetteWriteUnconfirmedException(RecetteFailure.Stopped);
        }
    }
}
