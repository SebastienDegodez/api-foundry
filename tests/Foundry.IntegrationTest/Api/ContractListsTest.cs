using System.Reflection;
using System.Text.RegularExpressions;
using Foundry.Domain.Contract;

namespace Foundry.IntegrationTest.Api;

/// <summary>The lists of values the contract of the HTTP API closes while the code may still add to them (#1205).</summary>
public sealed partial class ContractListsTest
{
    [Fact]
    public void Each_kind_of_change_Foundry_may_tell_is_listed()
    {
        var told = typeof(FacetKind).GetProperties(BindingFlags.Public | BindingFlags.Static).Select(kind => kind.GetValue(null)).OfType<FacetKind>()
            .Where(kind => kind.Compared).Select(kind => kind.Identifier).Order(StringComparer.Ordinal).ToList();

        var lists = Lists().Matches(File.ReadAllText(FoundryContract.Path)).Select(list => Words().Matches(list.Value).Select(word => word.Groups[1].Value).Order(StringComparer.Ordinal)).ToList();

        Assert.NotEmpty(lists);
        Assert.All(lists, list => Assert.Equal(told, list));
    }

    /// <summary>A list of kinds of change: the one that holds <c>enum-value</c>.</summary>
    [GeneratedRegex("enum: \\[[^\\]]*\"enum-value\"[^\\]]*\\]")]
    private static partial Regex Lists();

    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex Words();
}
