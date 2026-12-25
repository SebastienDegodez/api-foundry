using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in Python (FR-410): « acme-payments » gives the package <c>acme_payments</c> and the class
/// <c>AcmePaymentsClient</c>, in <c>src/generated/</c>. A package Python could not import, one that starts with a digit or is a
/// word of the language, is prefixed with <c>api_</c>. Lower case and <c>_</c> give several APIs the same package
/// (« Acme Payments », « acme-payments »): the file of the contract, which the lock names, holds the name of the API itself, so
/// that the client of one is never taken for that of the other (<see cref="ClientLock.RequireHeldBy"/>).
/// </summary>
internal sealed record PythonClientNaming : ClientNaming
{
    /// <summary>The words of Python, in lower case, and those Kiota reserves with them: it writes the code of such a package in a folder <c>_</c> of it.</summary>
    private static readonly HashSet<string> Reserved =
    [
        "and", "as", "assert", "async", "await", "break", "class", "continue", "def", "del", "dict", "elif", "else", "except", "false", "finally", "for", "from",
        "global", "if", "import", "in", "is", "lambda", "list", "none", "nonlocal", "not", "or", "pass", "property", "raise", "return", "true", "try", "while", "with", "yield",
    ];

    public override string Root => "src/generated";

    public override string SpaceOf(IReadOnlyList<string> words)
    {
        var name = string.Join('_', words).ToLowerInvariant();
        return char.IsAsciiDigit(name[0]) || Reserved.Contains(name) ? "api_" + name : name;
    }

    /// <summary>
    /// The path of the package, <c>src.generated.acme_payments</c>: Kiota removes the namespace it is given wherever it finds it in
    /// that of a module, so that the package alone, <c>orders</c>, would misplace the code of <c>/orders</c> or of
    /// <c>/customers/{id}/orders</c>, and no call would find it. The code imports its own modules relatively: it is read from
    /// <c>src</c> as from <c>src/generated</c>.
    /// </summary>
    public override string NamespaceOf(string space) => Root.Replace('/', '.') + "." + space;

    public override string ClassOf(IReadOnlyList<string> words) => string.Concat(SpaceOf(words).Split('_').Select(Capitalised)) + "Client";

    public override string ContractOf(ApiName api, IReadOnlyList<string> words) => Uri.EscapeDataString(api.Value);
}
