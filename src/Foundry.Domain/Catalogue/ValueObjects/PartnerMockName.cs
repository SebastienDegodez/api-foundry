using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The name of the mock of an API for one partner company (FR-604): <c>acme-payments--lumen-bank</c>, the same in Microcks and
/// in the sandbox repository. Each side is kept as it is when it is words of lower-case letters and digits joined by one
/// hyphen, and short enough for a folder; any other one is written so, followed by a print of the name it stands for, so that two APIs, or two companies,
/// never share a mock.
/// </summary>
public sealed partial record PartnerMockName
{
    private const string Separator = "--";
    private const int PrintLength = 8;

    /// <summary>The longest side kept as it is: the two together stay a name every file system takes.</summary>
    private const int Longest = 90;

    private PartnerMockName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The name of the mock of this API for this company, whatever its partnership.</summary>
    public static PartnerMockName Of(ApiName api, PartnerCompanyId company) => new(Side(api.Value) + Separator + Side(company.Value));

    private static string Side(string name) => name.Length <= Longest && Words().IsMatch(name) ? name : Rewritten(name);

    private static string Rewritten(string name) =>
        string.Join('-', NotAWord().Split(string.Concat(name.Take(Longest)).ToLowerInvariant()).Append(PrintOf(name)).Where(word => word.Length > 0));

    private static string PrintOf(string name) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..PrintLength];

    [GeneratedRegex(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Words();

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex NotAWord();
}
