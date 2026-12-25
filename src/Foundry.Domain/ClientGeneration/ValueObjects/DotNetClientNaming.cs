using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in .NET: « acme-payments » gives the namespace <c>AcmePayments</c> and the class <c>AcmePaymentsClient</c>, in
/// <c>src/Generated/</c>; a name that would start with a digit is prefixed with « Api ».
/// </summary>
internal sealed record DotNetClientNaming : ClientNaming
{
    public override string Root => "src/Generated";

    public override string SpaceOf(IReadOnlyList<string> words)
    {
        var name = string.Concat(words.Select(Capitalised));
        return char.IsAsciiDigit(name[0]) ? "Api" + name : name;
    }

    public override string NamespaceOf(string space) => space;

    public override string ClassOf(IReadOnlyList<string> words) => SpaceOf(words) + "Client";

    public override string ContractOf(ApiName api, IReadOnlyList<string> words) => SpaceOf(words);
}
