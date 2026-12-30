namespace Foundry.Domain.Contract;

/// <summary>The verdicts of one kind of fact, in a request and in a response (E1.14).</summary>
public sealed record FlowVerdicts(SignVerdicts Request, SignVerdicts Response)
{
    /// <summary>The verdict in this flow; in both, the worst of the two.</summary>
    public ChangeVerdict Of(MessageFlow flow, ChangeSign sign) => flow switch
    {
        MessageFlow.Request => Request.Of(sign),
        MessageFlow.Response => Response.Of(sign),
        _ => Request.Of(sign).Worst(Response.Of(sign)),
    };
}
