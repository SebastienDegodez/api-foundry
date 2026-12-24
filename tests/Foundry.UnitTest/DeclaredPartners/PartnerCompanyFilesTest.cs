using System.Text;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.DeclaredPartners;

/// <summary>The file of an exported partner company (FR-601, FR-603): what it says, whole, and nothing read of what is not one.</summary>
public sealed class PartnerCompanyFilesTest
{
    private const string Lumen =
        """{"schemaVersion":1,"company":{"id":"lumen-bank","name":"Lumen Group","address":"lumen-group","issuer":"https://login.lumenbank.example","administrator":"marc.roy@lumenbank.example"},"openings":["acme-orders","acme-payments"],"unnamedOpenings":2}""";

    private readonly PartnerCompanyFiles files = new();

    [Fact]
    public void What_is_written_reads_back_the_identifier_and_the_address_apart()
    {
        var read = Read(Lumen);

        Assert.Equal(("lumen-bank", "Lumen Group"), (read.Company.Id.Value, read.Company.Company.Name));
        Assert.Equal(["lumen-group", "lumen-bank"], read.Company.Portal.Addresses.Select(address => address.Value));
        Assert.Equal([new ApiName("acme-orders"), new ApiName("acme-payments")], read.Openings.Named);
        Assert.Equal((2, Lumen), (read.Openings.Unnamed, files.Write(read)));
        Assert.Equal(Lumen, files.Write(Read("\uFEFF" + Lumen + "\n")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"schemaVersion":"1"}""")]
    [InlineData("""{"schemaVersion":1.5}""")]
    [InlineData("""{"schemaVersion":1}""")]
    [InlineData("""{"schemaVersion":1,"company":null,"openings":[],"unnamedOpenings":0}""")]
    public void What_is_no_such_document_is_unreadable(string text) => Assert.Throws<PartnerFileUnreadableException>(() => Read(text));

    [Theory]
    [InlineData("\"openings\":", "\"opened\":")]
    [InlineData("\"unnamedOpenings\":2", "\"unnamedOpenings\":2,\"key\":\"secret\"")]
    [InlineData("\"unnamedOpenings\":2", "\"unnamedOpenings\":2,\"unnamedOpenings\":3")]
    [InlineData("\"unnamedOpenings\":2", "\"unnamedOpenings\":-1")]
    [InlineData("\"unnamedOpenings\":2", "\"unnamedOpenings\":null")]
    [InlineData("\"id\":\"lumen-bank\"", "\"id\":\"../lumen\"")]
    [InlineData("\"id\":\"lumen-bank\"", "\"id\":\"lumen-bank\",\"id\":\"norda-bank\"")]
    [InlineData("\"id\":\"lumen-bank\"", "\"ID\":\"lumen-bank\"")]
    [InlineData("\"name\":\"Lumen Group\"", "\"name\":null")]
    [InlineData("\"name\":\"Lumen Group\"", "\"name\":\"\\ud800\"")]
    [InlineData("\"acme-orders\"", "\"acme-payments\"")]
    [InlineData("\"acme-orders\"", "\" \"")]
    [InlineData("\"acme-orders\"", "null")]
    [InlineData("\"acme-orders\"", "7")]
    public void A_key_unknown_missing_or_twice_and_a_value_of_no_sense_are_unreadable(string written, string altered) =>
        Assert.Throws<PartnerFileUnreadableException>(() => Read(Lumen.Replace(written, altered, StringComparison.Ordinal)));

    [Fact]
    public void A_text_that_is_no_UTF_8_or_nested_without_end_is_unreadable()
    {
        Assert.Throws<PartnerFileUnreadableException>(() => files.Read(Encoding.Latin1.GetBytes(Lumen.Replace("Group", "Général", StringComparison.Ordinal))));
        Assert.Throws<PartnerFileUnreadableException>(() => Read("""{"schemaVersion":7,"deep":""" + new string('[', 40) + new string(']', 40) + "}"));
    }

    // Another version is told, whatever its other keys are.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(5_000_000_000)]
    public void Another_version_is_told(long version) =>
        Assert.Equal(version, Assert.Throws<PartnerFileVersionUnknownException>(() => Read($$"""{"schemaVersion":{{version}},"partner":null}""")).Version);

    [Fact]
    public void The_largest_file_is_read_and_a_byte_more_is_refused()
    {
        var largest = Lumen.PadRight(256 * 1024);

        Assert.Equal("lumen-bank", Read(largest).Company.Id.Value);
        Assert.Equal(256, Assert.Throws<PartnerFileTooLargeException>(() => Read(largest + " ")).Kibibytes);
    }

    [Fact]
    public void A_name_an_address_an_issuer_and_an_administrator_are_refused_as_the_declaration_refuses_them()
    {
        Assert.Throws<PartnerCompanyNameUnreadableException>(() => Read(Lumen.Replace("Lumen Group", "!!!", StringComparison.Ordinal)));
        Assert.Throws<PartnerPortalAddressUnreadableException>(() => Read(Lumen.Replace("lumen-group", "Lumen/Group", StringComparison.Ordinal)));
        Assert.Throws<PartnerIssuerUnreadableException>(() => Read(Lumen.Replace("https:", "ftp:", StringComparison.Ordinal)));
        Assert.Throws<PartnerAdministratorUnreadableException>(() => Read(Lumen.Replace("marc.roy@lumenbank.example", "marc", StringComparison.Ordinal)));
    }

    private PartnerCompanyExport Read(string text) => files.Read(Encoding.UTF8.GetBytes(text));
}
