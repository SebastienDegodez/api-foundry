namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in TypeScript (FR-410): « acme-payments » gives the folder <c>acmePayments</c> and the class
/// <c>AcmePaymentsClient</c>, in <c>src/api/generated/</c>.
/// </summary>
internal sealed record TypeScriptClientNaming : PackageClientNaming
{
    public override string Root => "src/api/generated";

    /// <summary>Kiota fails on a client of such a name, and writes nothing.</summary>
    protected override string Reserved =>
        "baserequestbuilder break case catch class const continue debugger default do else enum error export extends false finally for " +
        "function if import in instanceof multipartbody new null package return super switch this throw true try typeof var void while " +
        "with";

    /// <summary>The path of the folder, for the reason <see cref="PythonClientNaming.NamespaceOf"/> gives.</summary>
    public override string NamespaceOf(string space) => "src.api.generated." + space;

    protected override string Joined(IReadOnlyList<string> words) => string.Concat(words.Select((word, rank) => rank == 0 ? word : Capitalised(word)));
}
