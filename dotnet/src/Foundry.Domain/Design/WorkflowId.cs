namespace Foundry.Domain.Design;

/// <summary>
/// The id of a workflow (<c>payer-une-commande</c>), unique in what one request builds; it names the file
/// <c>arazzo/&lt;id&gt;.arazzo.yaml</c>.
/// </summary>
public sealed record WorkflowId(string Value)
{
    private const string Folder = "arazzo/";
    private const string Extension = ".arazzo.yaml";

    public string File() => Folder + FileName();

    public string FileName() => Value + Extension;
}
