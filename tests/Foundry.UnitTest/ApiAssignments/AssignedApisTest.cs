using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ApiAssignments;

/// <summary>The one rule that tells the owner of an API (A4.1): the space it is assigned to, else the owner its repositories tell.</summary>
public sealed class AssignedApisTest
{
    private static readonly TeamSpaceId Paiements = new("paiements");
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly ApiName Facture = new("api-facture");
    private static readonly ApiName Stock = new("api-stock");

    private static readonly AssignedApis Assignments = new(new Dictionary<ApiName, TeamSpaceId> { [Stock] = Paiements, [Facture] = Paiements });

    [Fact]
    public void An_assignment_gives_the_API_to_one_space_alone_whatever_its_repositories_tell()
    {
        Assert.All([ApiOwner.Common(), ApiOwner.Unknown(), ApiOwner.Of([Checkout]), ApiOwner.Of([Checkout, Paiements])],
            told => Assert.Equal(ApiOwner.Of([Paiements]), Assignments.OwnerOf(Facture, told)));
    }

    [Fact]
    public void Without_an_assignment_its_repositories_tell_the_owner()
    {
        Assert.All([ApiOwner.Common(), ApiOwner.Unknown(), ApiOwner.Of([Checkout])], told => Assert.Equal(told, AssignedApis.None.OwnerOf(Facture, told)));
        Assert.Equal(ApiOwner.Of([Checkout]), Assignments.OwnerOf(new ApiName("API-Facture"), ApiOwner.Of([Checkout])));
    }

    [Fact]
    public void An_assignment_takes_the_API_from_every_other_space() => Assert.Equal(
        (true, false, true),
        (Assignments.LeaveTo(Paiements, Facture), Assignments.LeaveTo(Checkout, Facture), AssignedApis.None.LeaveTo(Checkout, Facture)));

    [Fact]
    public void Each_space_is_named_once_and_the_APIs_by_name()
    {
        Assert.Equal([Paiements], Assignments.Spaces());
        Assert.Equal([Facture, Stock], Assignments.Names());
    }
}
