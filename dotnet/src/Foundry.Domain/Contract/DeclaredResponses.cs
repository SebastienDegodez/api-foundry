using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The responses one operation declares, in contract order (E1.9).</summary>
public sealed record DeclaredResponses(ValueList<DeclaredResponse> Values)
{
    /// <summary>Whether one of them is a client error response.</summary>
    public bool DeclareClientError() => Values.Any(response => response.IsClientError());

    /// <summary>Whether one of them answers this status (<c>403</c>), written as is or as its range (<c>4XX</c>).</summary>
    public bool Declare(string status) => Values.Any(response => response.Answers(status));

    /// <summary>Whether some of them have a body and none of those bodies an example.</summary>
    public bool LackExamples() =>
        Values.Any(response => response.Body != ResponseBody.None) && Values.All(response => response.Body != ResponseBody.WithExample);
}
