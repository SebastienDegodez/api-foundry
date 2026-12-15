namespace Foundry.Domain.Design;

/// <summary>Repository path of an API's examples file, <c>examples/&lt;ApiSlug&gt;.examples.yaml</c> (PRD §10).</summary>
public sealed record ExamplesFileName(ApiSlug Slug)
{
    /// <summary>The folder of the API's files, under the output directory.</summary>
    public const string Folder = "examples";

    public string Path() => Folder + "/" + Slug.Value + ".examples.yaml";
}
