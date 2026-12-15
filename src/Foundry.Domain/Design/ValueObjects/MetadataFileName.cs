namespace Foundry.Domain.Design;

/// <summary>
/// The APIMetadata file of an API, beside its examples file and named like it (#626):
/// <c>examples/&lt;ApiSlug&gt;.metadata.yaml</c>.
/// </summary>
public sealed record MetadataFileName(ApiSlug Slug)
{
    public string Name() => Slug.Value + ".metadata.yaml";

    public string Path() => ExamplesFileName.Folder + "/" + Name();
}
