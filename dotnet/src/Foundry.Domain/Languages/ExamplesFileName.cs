namespace Foundry.Domain.Languages;

/// <summary>Repository path of an API's examples file, <c>examples/&lt;ApiSlug&gt;.examples.yaml</c> (PRD §10).</summary>
public sealed record ExamplesFileName(ApiSlug Slug)
{
    public string Path() => "examples/" + Slug.Value + ".examples.yaml";
}
