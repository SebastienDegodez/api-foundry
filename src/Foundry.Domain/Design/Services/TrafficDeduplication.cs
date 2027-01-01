namespace Foundry.Domain.Design;

/// <summary>
/// <c>traffic.dedup v1</c> on one contract (E2.16, PRD §8): each call that matched an operation is read against the fields
/// the contract declares for that operation and its response status, and counted in its class; the first call of a class
/// gives its candidate. One pass, one lookup per call.
/// </summary>
internal sealed class TrafficDeduplication
{
    private readonly RestContract contract;
    private readonly ObservedCases cases;

    internal TrafficDeduplication(RestContract contract)
    {
        this.contract = contract;
        cases = new ObservedCases();
    }

    internal void Observe(ObservedCall call, OperationMatch match)
    {
        var fields = contract.Operation(match.Operation)?.ObservedFields(call.Status()) ?? ObservedFields.None();
        var reading = fields.Read(match.Operation, call.ResponseShape(), call.Values(match));
        cases.Count(reading, name => new FirstCall(call.Candidate(match, name, reading.Outside()), null));
    }

    internal ObservedCases Cases() => cases;
}
