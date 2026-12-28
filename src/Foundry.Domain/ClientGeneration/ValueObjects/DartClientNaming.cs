namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in Dart (FR-410): « acme-payments » gives the folder <c>acme_payments</c> and the class
/// <c>AcmePaymentsClient</c>, in <c>lib/src/generated/</c>.
/// </summary>
internal sealed record DartClientNaming : PackageClientNaming
{
    public override string Root => "lib/src/generated";

    /// <summary>Kiota writes the code of such a client in a folder <c>_</c> of it.</summary>
    protected override string Reserved =>
        "abstract as assert async await base baserequestbuilder bool break case catch class clone const continue covariant default " +
        "deferred do double dynamic else enum export extends extension external factory false final finally for function get hide if " +
        "implements import in index int interface is late library mixin new null of on operator override part required rethrow return " +
        "sealed set show static stream string super switch sync this throw true try type typedef var void when while with yield";

    /// <summary>The path of the folder, for the reason <see cref="PythonClientNaming.NamespaceOf"/> gives.</summary>
    public override string NamespaceOf(string space) => "lib.src.generated." + space;

    protected override string Joined(IReadOnlyList<string> words) => string.Join('_', words);
}
