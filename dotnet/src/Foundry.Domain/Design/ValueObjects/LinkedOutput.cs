namespace Foundry.Domain.Design;

/// <summary>
/// An output of an earlier step, as a link of its success response gives it: named after the link's parameter
/// (<c>orderId</c>), its runtime expression the link's (<c>$response.body#/id</c>), and where the link comes from (E3.4).
/// </summary>
public sealed record LinkedOutput(OutputSource Source, LinkParameter Link)
{
    /// <summary>The step that gives it.</summary>
    public StepId Producer => Source.Step;

    public LinkSource Origin => Source.Origin;

    /// <summary>The link's parameter name without its location (<c>path.orderId</c>).</summary>
    public string Name => Link.Name[(Link.Name.IndexOf('.', StringComparison.Ordinal) + 1)..];

    public string Expression => Link.Expression;
}
