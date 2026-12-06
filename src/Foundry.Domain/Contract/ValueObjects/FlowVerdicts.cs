namespace Foundry.Domain.Contract;

/// <summary>The verdicts of one kind of fact, in a request and in a response (E1.14).</summary>
public sealed record FlowVerdicts(SignVerdicts Request, SignVerdicts Response)
{
    public ChangeVerdict Of(MessageFlow flow, ChangeSign sign) => (flow == MessageFlow.Request ? Request : Response).Of(sign);
}
