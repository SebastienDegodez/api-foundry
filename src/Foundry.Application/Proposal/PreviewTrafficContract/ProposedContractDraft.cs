using Foundry.Application.Shared.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The contract to propose from a flow's consolidation (FR-107), structure only (NFR-02): the flow and the file its contract
/// leaves as, each operation with its method, confirmed path pattern, calls and fields (place, path, whether required, the
/// types seen), and the generated document, which writes names, types and <c>required</c> lists only. The patterns still to
/// confirm are left out, their text may hold a segment of an observed path, and so is what the inference did not read.
/// </summary>
internal static class ProposedContractDraft
{
    internal static ProposedContractContent Of(ConsolidatedContractViewModel contract, TrafficContractDelivery delivery) => new(
        new ProposedFlow(new TrafficFlowName(contract.Flow), new ItemName(delivery.File())),
        new ContractStructure(new ProposedOperations(contract.Operations.Select(Operation)), new DocumentText(contract.Document)));

    private static ProposedOperation Operation(ConsolidatedContractViewModel.OperationView operation) => new(
        new OperationRoute(new RouteMethod(operation.Method), new RoutePath(operation.Path)),
        new OperationEvidence(new CallsSeen(operation.Calls), new ProposedFields(operation.Fields.Select(Field))));

    private static ProposedField Field(ConsolidatedContractViewModel.InferredFieldView field) => new(
        new FieldPlacement(new BodyPlace(field.Place), new BodyPath(field.Path)),
        new FieldSchema(Presence(field.Required), new FieldTypes(field.Types.Select(type => new FieldType(type.Type)))));

    private static FieldPresence Presence(bool required) => required ? FieldPresence.Required : FieldPresence.Optional;
}
