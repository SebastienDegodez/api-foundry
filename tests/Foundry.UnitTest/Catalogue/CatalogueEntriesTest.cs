using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The order of the catalogue (FR-101, FR-102), a rule no acceptance criterion reaches: the entries are sorted by name
/// regardless of case, and two names that differ only by case are two entries, the upper case first; the entries but some
/// names (A5.2) know none of them as a first version, so that a hidden API never tells it exists.
/// </summary>
public sealed class CatalogueEntriesTest
{
    [Fact]
    public void The_entries_are_sorted_by_name_regardless_of_case_and_two_names_that_differ_by_case_are_two_entries()
    {
        var entries = CatalogueEntries.MostRecentOf([Entry("orders"), Entry("Orders"), Entry("Billing"), Entry("acme-payments")]);

        Assert.Equal(["acme-payments", "Billing", "Orders", "orders"], entries.Select(entry => entry.Api.Identity.Name.Value));
    }

    [Fact]
    public void The_entries_but_some_names_know_none_of_them_as_a_first_version()
    {
        var hidden = new ApiName("acme-ledger");
        var entries = CatalogueEntries.Of([Entry("acme-ledger"), Entry("acme-payments")], [hidden, new ApiName("acme-payments")]);

        var seen = entries.Except(new HashSet<ApiName> { hidden });

        Assert.Equal((false, true), (seen.IsFirstVersion(hidden), seen.IsFirstVersion(new ApiName("acme-payments"))));
    }

    private static CatalogueEntry Entry(string name) =>
        new(new ServedApi(ApiIdentity.Of(name, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null)));
}
