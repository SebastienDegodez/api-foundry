using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// What one operation may spend (§11 Données, cost): places, characters; what goes beyond is not added, never refused,
/// and counted. And the parameters a consolidated document never names. Port of InferenceBudgetTest.java.
/// </summary>
public sealed class InferenceBudgetTests
{
    private readonly Omissions omissions = new();

    [Fact]
    public void AtMostFourHundredPlacesPerOperationTheOthersCounted()
    {
        var budget = new InferenceBudget(new DocumentBudget(omissions));

        Assert.Equal(InferenceBudget.Places, Enumerable.Range(0, InferenceBudget.Places + 5).Count(_ => budget.Place()));
        Assert.False(budget.Place());
        Assert.Equal(new Dictionary<Omission, int> { [Omission.Field] = 6 }, omissions.Made());
    }

    [Fact]
    public void AtMostFourThousandPlacesForAllTheOperationsOfADocumentTheOthersCounted()
    {
        var document = new DocumentBudget(omissions);
        int operations = DocumentBudget.Places / InferenceBudget.Places;

        long taken = Enumerable.Range(0, operations + 1).Select(_ => new InferenceBudget(document))
            .Sum(budget => (long)Enumerable.Range(0, InferenceBudget.Places).Count(_ => budget.Place()));

        Assert.Equal(DocumentBudget.Places, taken);
        Assert.Equal(new Dictionary<Omission, int> { [Omission.Field] = InferenceBudget.Places }, omissions.Made());
    }

    [Fact]
    public void AtMostTwoMebibytesOfBodyTextPerOperationTheOthersCounted()
    {
        var budget = new InferenceBudget(new DocumentBudget(omissions));
        string mebibyte = new('a', 1_048_576);

        Assert.Equal(2, Enumerable.Range(0, 3).Count(_ => budget.Read(mebibyte)));
        Assert.True(budget.Read(""));
        Assert.False(budget.Read("a"));
        Assert.Equal(2, omissions.Count(Omission.Body));
        Assert.Equal(0, omissions.Count(Omission.Field));
    }

    [Fact]
    public void NothingOmittedCountsNothing()
    {
        new InferenceBudget(new DocumentBudget(omissions)).Omit(Omission.Status, 0);

        Assert.Empty(omissions.Made());
        omissions.Add(Omission.Name, 2);
        omissions.Add(Omission.Body, 1);
        Assert.Equal([Omission.Body, Omission.Name], omissions.Made().Keys);
    }

    [Fact]
    public void APropertyBeyondTheBudgetIsNotAdded()
    {
        var budget = new InferenceBudget(new DocumentBudget(omissions));
        foreach (int _ in Enumerable.Range(0, InferenceBudget.Places - 1))
        {
            budget.Place();
        }

        var members = new OrderedDictionary<string, IBodyValue>
        {
            ["kept"] = new BodyScalar(ObservedKind.String),
            ["dropped"] = new BodyScalar(ObservedKind.String),
        };
        var observed = new SchemaTally();
        var array = new SchemaTally();

        observed.Add(new BodyObject(new BodyMembers(members)), budget);
        array.Add(new BodyArray([new BodyScalar(ObservedKind.String)]), budget);

        Assert.Equal(["type: object", "properties > kept > type: string", "required[0]: kept"], FlatDocument.Lines(observed.Schema()));
        Assert.Equal(["type: array"], FlatDocument.Lines(array.Schema()));
        Assert.Equal(2, omissions.Count(Omission.Field));
    }

    [Fact]
    public void CredentialsAreHiddenWithoutCase()
    {
        var hidden = new HiddenParameters(["API_KEY", "access_token", "x-amz-signature"]);

        Assert.True(hidden.Hides(" Api_Key "));
        Assert.True(hidden.Hides("ACCESS_TOKEN"));
        Assert.True(hidden.Hides("X-Amz-Signature"));
        Assert.False(hidden.Hides("X-Amz-Date"));
        Assert.False(hidden.Hides("page"));
    }

    [Fact]
    public void AFieldIsRequiredWhenPresentInEveryObject()
    {
        Assert.True(new Presence(40, 40).Required());
        Assert.False(new Presence(37, 40).Required());
    }
}
