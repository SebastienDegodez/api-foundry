namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in Ruby (FR-410): « acme-payments » gives the folder <c>acme_payments</c>, the module
/// <c>Generated::AcmePayments</c> and the class <c>AcmePaymentsClient</c>, in <c>lib/generated/</c>.
/// </summary>
internal sealed record RubyClientNaming : PackageClientNaming
{
    public override string Root => "lib/generated";

    /// <summary>Kiota writes the code of such a client in a folder <c>_escaped</c> of it.</summary>
    protected override string Reserved =>
        "baserequestbuilder alias and begin break case class def do else elsif end ensure false for if initialize module next nil not " +
        "object_id objectid or redo rescue retry return self super then true undef unless until when while";

    /// <summary>The module, as Kiota is given it: <c>Generated.AcmePayments</c>.</summary>
    public override string NamespaceOf(string space) => "Generated." + string.Concat(space.Split('_').Select(Capitalised));

    protected override string Joined(IReadOnlyList<string> words) => string.Join('_', words);
}
