using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// What a refusal of <c>foundry call</c> or <c>foundry apis</c> is told as (FR-501, FR-503): the code of its reason, the same in
/// every language, its message in the language of the person, and the exit code of <c>foundry call</c>. A failure of no known
/// kind is told under <paramref name="failed"/>. An API the instance does not serve to the person is unknown in the words of the
/// command line, which name no API: one hidden from them reads as one that does not exist.
/// </summary>
internal sealed class CallRefusals(MessageBundle messages, string failed)
{
    /// <summary>The first status of an error of a server, which no change of the request mends.</summary>
    public const int FirstServerError = 500;

    private const string InstanceRefused = "FoundryRefused";

    public (int Code, string Reason, string Message) Of(Exception refusal) => refusal switch
    {
        UsageRefusedException usage => (ExitCode.CallUsage, usage.Message, usage.MessageIn(messages)),
        OperationNotFoundException unknown => (ExitCode.CallUsage, OperationNotFoundException.Reason, messages.Text("call.operationUnknown", unknown.Operation, unknown.Api.Value)),
        ApiWithoutOwnerException { Knowledge: OwnerKnowledge.Unknown } unknown => (ExitCode.CallUsage, ApiWithoutOwnerException.Reason, messages.Text("ApiOwnerUnknown", unknown.Api.Value)),
        ApiWithoutOwnerException common => Told(ExitCode.CallUsage, ApiWithoutOwnerException.Reason, common.Api.Value),
        ProtocolNotCallableException other => Told(ExitCode.CallUsage, ProtocolNotCallableException.Reason, other.Api.Value, other.Protocol.Name),
        CallArgumentRefusedException refused => Told(ExitCode.CallUsage, CallArgumentRefusedException.Reason + "." + refused.Flaw, refused.Argument, refused.Expected),
        DeclaredResponsesUnknownException unread => Told(ExitCode.CallUnexpected, DeclaredResponsesUnknownException.Reason, unread.Api.Value),
        DeclaredResponsesNotServedException old => Told(ExitCode.CallUnexpected, DeclaredResponsesNotServedException.Reason, old.Api.Value),
        OperationFieldsNotServedException old => Told(ExitCode.CallUnexpected, OperationFieldsNotServedException.Reason, old.Api.Value),
        NoCallableOperationException none => Told(ExitCode.CallUsage, NoCallableOperationException.Reason, none.Api.Value),
        VersionChangedMeanwhileException changed => Told(ExitCode.CallUnexpected, VersionChangedMeanwhileException.Reason, changed.Api.Value),
        CatalogueAnswerUnreadableException => Told(ExitCode.CallUnexpected, CatalogueAnswerUnreadableException.Reason),
        WriteOnRecetteRefusedException => Told(ExitCode.CallUsage, WriteOnRecetteRefusedException.Reason),
        RecetteAccessUnsupportedException { Declared.Count: 0 } none => Told(ExitCode.CallUsage, RecetteAccessUnsupportedException.Reason + ".None", none.Api.Value),
        RecetteAccessUnsupportedException other => Told(ExitCode.CallUsage, RecetteAccessUnsupportedException.Reason, other.Api.Value, string.Join(", ", other.Declared)),
        RecetteAccessUnknownException unread => Told(ExitCode.CallUnexpected, RecetteAccessUnknownException.Reason, unread.Api.Value),
        RecetteAccessNotServedException old => Told(ExitCode.CallUnexpected, RecetteAccessNotServedException.Reason, old.Api.Value),
        RecetteSecretSharedException shared => Told(ExitCode.CallUsage, RecetteSecretSharedException.Reason, shared.Api.Value, string.Join(", ", shared.Others.Select(other => other.Value)), shared.Variable.Name),
        RecetteNotDeclaredException undeclared => Told(ExitCode.CallUnexpected, RecetteNotDeclaredException.Reason, undeclared.Api.Value),
        RecetteUnreachableException silent => Told(ExitCode.CallUnexpected, RecetteUnreachableException.Reason + "." + silent.Failure),
        RecetteWriteUnconfirmedException unconfirmed => Told(unconfirmed.Failure == RecetteFailure.Stopped ? ExitCode.Interrupted : ExitCode.CallUnexpected, RecetteWriteUnconfirmedException.Reason + "." + unconfirmed.Failure),
        MockAddressUnknownException => Told(ExitCode.CallUnexpected, MockAddressUnknownException.Reason),
        MockUnreachableException => Told(ExitCode.CallUnexpected, MockUnreachableException.Reason),
        FoundryUnreachableException unreachable => Told(ExitCode.CallUnexpected, "FoundryUnreachable", unreachable.Address),
        FoundryRefusedException { Reason: ApiNotInCatalogueException.Reason } => Told(ExitCode.CallUsage, ApiNotInCatalogueException.Reason),
        FoundryRefusedException refused => (
            refused.Status >= FirstServerError ? ExitCode.CallUnexpected : ExitCode.CallUsage,
            string.IsNullOrWhiteSpace(refused.Reason) ? InstanceRefused : refused.Reason,
            string.IsNullOrWhiteSpace(refused.Message) ? messages.Text(InstanceRefused, refused.Status) : refused.Message),
        _ => Told(ExitCode.CallUnexpected, failed, refusal.Message),
    };

    /// <summary>A refusal whose message is kept under the code of its reason.</summary>
    private (int Code, string Reason, string Message) Told(int code, string reason, params object[] parameters) => (code, reason, messages.Text(reason, parameters));
}
