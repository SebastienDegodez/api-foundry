namespace Foundry.Application.Catalogue;

/// <summary>The words of a public API: its version and its protocol, never its owner.</summary>
internal static class PublicApiWords
{
    /// <summary>« version 2.3.0 · REST ».</summary>
    public static Phrase Notes(PublicApiView api) =>
        Phrase.Separated(Phrase.Label("ui.operations.separator"), [Phrase.Label("ui.public.version", Phrase.Text(api.Version)), Phrase.Label("ui.catalogue.protocol." + api.Protocol)]);
}
