using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The field a correction teaches (E4.2): the corrected path without its place in the example nor its array indexes,
/// bounded, never a credential (§11 Données). Port of MemoryFieldTest.java.
/// </summary>
public sealed class MemoryFieldTests
{
    [Theory]
    [InlineData("response.body[0].customer.id", "customer.id")]
    [InlineData("request.body.customer.id", "customer.id")]
    [InlineData("request.parameters.orderId", "orderId")]
    [InlineData("request.body.items[12].sku", "items.sku")]
    [InlineData("response.body.status", "status")]
    public void TheFieldIsThePathWithoutItsPlaceNorItsIndexes(string path, string field)
    {
        Assert.Equal(new MemoryField(field), MemoryField.LearnedAt(path));
    }

    [Theory]
    [InlineData("request.body")]
    [InlineData("response.status")]
    [InlineData("request.headers.x-id")]
    [InlineData("request.body.a b")]
    [InlineData("request.body.a..b")]
    [InlineData("request.body.")]
    [InlineData("customer.id")]
    public void APathOutOfAPlaceOrOfAnotherShapeTeachesNothing(string path)
    {
        Assert.Null(MemoryField.LearnedAt(path));
    }

    [Fact]
    public void NoPathTeachesNothing()
    {
        Assert.Null(MemoryField.LearnedAt(null));
    }

    [Fact]
    public void AFieldHoldsAtMost128Characters()
    {
        var longest = new string('a', 64) + "." + new string('b', 63);

        Assert.Equal(new MemoryField(longest), MemoryField.Named(longest));
        Assert.Null(MemoryField.Named(longest + "b"));
        Assert.Null(MemoryField.Named(null));
        Assert.Null(MemoryField.Named(""));
        Assert.Throws<ArgumentException>(() => new MemoryField(longest + "b"));
        Assert.Throws<ArgumentException>(() => new MemoryField("customer id"));
    }

    [Theory]
    [InlineData("user.password")]
    [InlineData("passwd")]
    [InlineData("account.passphrase")]
    [InlineData("client_secret")]
    [InlineData("accessToken")]
    [InlineData("x.apiKey")]
    [InlineData("api-key")]
    [InlineData("authorization")]
    [InlineData("credentials")]
    [InlineData("card.pin")]
    [InlineData("cvv")]
    [InlineData("card.CVC")]
    [InlineData("headers.Authorization")]
    public void AFieldNamingACredentialIsKnown(string name)
    {
        Assert.True(new MemoryField(name).NamesCredential(), name);
    }

    [Theory]
    [InlineData("customer.id")]
    [InlineData("pinned")]
    [InlineData("spinner")]
    [InlineData("shipping")]
    [InlineData("options")]
    [InlineData("status")]
    [InlineData("cvvx")]
    public void AFieldNamingNoCredentialIsNot(string name)
    {
        Assert.False(new MemoryField(name).NamesCredential(), name);
    }

    [Fact]
    public void AFieldIsNamedByItsKeyIgnoringCaseAndSurroundingSpaces()
    {
        var field = new MemoryField("customer.id");

        Assert.True(field.IsNamed(" Customer.ID "));
        Assert.False(field.IsNamed("customer"));
        Assert.False(field.IsNamed(null));
    }

    [Fact]
    public void ItsFileIsNamedAfterIt()
    {
        Assert.Equal(new DictionaryName("order.status.yaml"), new MemoryField("order.status").FileName(1));
        Assert.Equal(new DictionaryName("order.status-2.yaml"), new MemoryField("order.status").FileName(2));
    }
}
