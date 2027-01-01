using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractScores;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Application.PipelineGeneration;
using Foundry.Toolkit.FoundryInstances;
using Foundry.Toolkit.Messages;

namespace Foundry.Cli;

/// <summary>
/// Turns what stopped a run into its message, in the person's language, and its exit code: a usage error
/// (<see cref="ExitCode.Usage"/>), a check that failed (<see cref="ExitCode.CheckFailed"/>, also when the Foundry instance
/// blocks a delivery on its checks), any other refusal of the core, of the Foundry instance or of a file
/// (<see cref="ExitCode.Impossible"/>). The refusals of the core a generation meets (technique, team folder, contract) join the list.
/// </summary>
internal sealed class Refusals(MessageBundle messages, TextWriter errors)
{
    public int ExitCodeOf(Exception refusal)
    {
        if (refusal is UsageRefusedException usage)
        {
            errors.Write(usage.MessageIn(messages) + "\n");
            return ExitCode.Usage;
        }
        if (refusal is TechniqueNotSupportedException technique)
        {
            errors.Write(messages.Text("TechniqueNotSupported", technique.Technique) + "\n");
            return ExitCode.Usage;
        }
        if (refusal is TechniqueNotForEventsException events)
        {
            errors.Write(messages.Text(TechniqueNotForEventsException.Reason, events.Technique) + "\n");
            return ExitCode.Usage;
        }
        if (refusal is TechniqueNotForGraphQlException graphQl)
        {
            errors.Write(messages.Text(TechniqueNotForGraphQlException.Reason, graphQl.Technique) + "\n");
            return ExitCode.Usage;
        }
        if (refusal is TechniqueNotForGrpcException grpc)
        {
            errors.Write(messages.Text(TechniqueNotForGrpcException.Reason, grpc.Technique) + "\n");
            return ExitCode.Usage;
        }
        if (refusal is ClientLanguageNotAvailableException language)
        {
            errors.Write(messages.Text("ClientLanguageNotAvailable", language.Language, string.Join(", ", language.Delivered.Select(delivered => delivered.Value))) + "\n");
            return ExitCode.Usage;
        }
        if (refusal is ClientLanguageNotOfferedException elsewhere)
        {
            errors.Write(messages.Text(ClientLanguageNotOfferedException.Reason, elsewhere.Language.Value, elsewhere.Offered) + "\n");
            return ExitCode.Usage;
        }
        if (refusal is DeliveryBlockedException)
        {
            errors.Write(messages.Text("DeliveryBlocked") + "\n");
            return ExitCode.CheckFailed;
        }
        var blocked = refusal is FoundryRefusedException { Reason: "DeliveryBlocked" };
        errors.Write(Impossible(refusal) + "\n");
        return blocked ? ExitCode.CheckFailed : ExitCode.Impossible;
    }

    private string Impossible(Exception refusal) => refusal switch
    {
        ContractNotSupportedException or ImportedContractNotSupportedException => messages.Text("ContractNotSupported"),
        ContractNotSelfContainedException leaving => messages.Text(ContractNotSelfContainedException.Reason, TerminalText.Of(leaving.Reference)),
        GraphQlSchemaTooLargeException large => messages.Text(GraphQlSchemaTooLargeException.Reason, large.Characters),
        GraphQlSchemaUnnamedException => messages.Text(GraphQlSchemaUnnamedException.Reason),
        ProtoSyntaxNotImportedException => messages.Text(ProtoSyntaxNotImportedException.Reason),
        ContractNotReadableException unreadable => messages.Text("ContractNotReadable." + unreadable.Reason.Code()),
        AuditRulesInvalidException rules => messages.Text(AuditRulesInvalidException.Reason, rules.Entry),
        AuditRulesUnreadableException => messages.Text("AuditRulesNotReadable"),
        ContractWithoutOperationException => messages.Text("ContractWithoutOperation"),
        DuplicateOperationException duplicate => messages.Text("DuplicateOperation", duplicate.Operation.Value),
        SeedMissingException missing => messages.Text("SeedMissing", missing.File, missing.Key),
        ExamplesModeNotSupportedException mode => messages.Text("ExamplesModeNotSupported", mode.Mode),
        PullRequestLanguageNotSupportedException language => messages.Text("PrLanguageNotSupported", language.Language),
        DictionaryNotReadableException dictionary => messages.Text("DictionaryNotReadable", dictionary.Name.Value),
        TeamDictionaryNotReadableException dictionary => messages.Text("DictionaryNotReadable", dictionary.Dictionary),
        DuplicateAlgorithmException duplicate => messages.Text("DuplicateAlgorithm", duplicate.Algorithm.Text(), duplicate.FirstSource().Name, duplicate.SecondSource().Name),
        MicrocksUnavailableException or ImportedContractsUnavailableException => messages.Text("MicrocksUnavailable"),
        ImportedApiNotFoundException notFound => messages.Text("ImportedApiNotFound", notFound.Api.DisplayName()),
        ClientGeneratorMissingException { Installed: null } missing => messages.Text("ClientGeneratorMissing", missing.Expected.Value),
        ClientGeneratorMissingException other => messages.Text("ClientGeneratorOtherVersion", other.Expected.Value, other.Installed!.Value),
        GoModuleMissingException => messages.Text(GoModuleMissingException.Reason),
        ClientGenerationFailedException { ExitCode: 0 } empty => messages.Text("ClientGenerationEmpty", empty.Output.Trim()),
        ClientGenerationFailedException failed => messages.Text("ClientGenerationFailed", failed.ExitCode, failed.Output.Trim()),
        ClientNameUnderivableException underivable => messages.Text("ClientNameUnderivable", underivable.Api.Value),
        OperationsNotInContractException unknown => messages.Text("OperationsNotInContract", string.Join(", ", unknown.Operations)),
        LockedVersionNotServedException notServed => messages.Text("LockedVersionNotServed", notServed.Api.Name.Value, notServed.Api.Version.Value, ShellWord.Of(notServed.Api.Name.Value), notServed.Language.Value),
        ClientLockNotFromFoundryException foreign => messages.Text("ClientLockNotFromFoundry", foreign.Lock),
        ClientLockUnreadableException unreadable => messages.Text(ClientLockUnreadableException.Reason, unreadable.Lock),
        ClientOfAnotherLanguageException other => messages.Text(ClientOfAnotherLanguageException.Reason, other.Folder, other.Found.Value),
        ClientOfAnotherApiException other => messages.Text(ClientOfAnotherApiException.Reason, other.Folder, other.Contract.Value),
        LockedOperationsNotInContractException gone => messages.Text(LockedOperationsNotInContractException.Reason, string.Join(", ", gone.Filters)),
        HeldContractUnreadableException => messages.Text(HeldContractUnreadableException.Reason),
        HeldContractNotSelfContainedException leaving => messages.Text(HeldContractNotSelfContainedException.Reason, leaving.Reference),
        ContractDownloadRefusedException download => messages.Text(download.Reason, download.Host, download.Status ?? 0),
        ContractFileTakenException taken => messages.Text("ContractFileTaken", taken.File),
        ContractVersionUnnamableException unnamable => messages.Text("ContractVersionUnnamable", unnamable.Version.Value),
        ClientWrittenOutsideItsFolderException outside => messages.Text("ClientWrittenOutsideItsFolder", outside.Folder.Value, string.Join(", ", outside.Files.Select(file => file.Value))),
        SdkManifestUnreadableException unreadable => messages.Text(SdkManifestUnreadableException.Reason, unreadable.File),
        SdkCheckoutOfAnotherApiException other => messages.Text(SdkCheckoutOfAnotherApiException.Reason, other.Held.Value, other.Asked.Value),
        SdkContractUnreadableException unreadable => messages.Text(SdkContractUnreadableException.Reason, unreadable.Api.Value),
        SdkChangelogUnreadableException => messages.Text(SdkChangelogUnreadableException.Reason),
        ClientFolderLinkedException linked => messages.Text("ClientFolderLinked", linked.Link),
        FoundryRefusedException refused => string.IsNullOrWhiteSpace(refused.Message) ? messages.Text("FoundryRefused", refused.Status) : refused.Message,
        FoundryUnreachableException unreachable => messages.Text("FoundryUnreachable", unreachable.Address),
        MissingMessageException missing => messages.Text("GenerationImpossible", missing.Message),
        FileNotWritableException file => messages.Text("FileNotWritable", file.Message),
        ExamplesFileNotMergeableException => messages.Text("ExamplesFileNotMergeable"),
        IOException file => messages.Text("FileError", file.Message),
        _ => messages.Text("GenerationImpossible", refusal.GetType().FullName + ": " + Plain(refusal)),
    };

    /// <summary>The message without the " (Parameter 'name')" suffix .NET adds to an argument exception.</summary>
    private static string Plain(Exception refusal) =>
        refusal is ArgumentException { ParamName: { } name } && refusal.Message.EndsWith($" (Parameter '{name}')", StringComparison.Ordinal)
            ? refusal.Message[..^$" (Parameter '{name}')".Length]
            : refusal.Message;
}
