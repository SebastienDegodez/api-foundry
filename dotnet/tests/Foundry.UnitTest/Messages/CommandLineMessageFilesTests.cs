using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.Messages;

/// <summary>Ports MessageFilesTest.java: the French and English message files of the command line hold the same keys (E1.21), and every refusal of <c>foundry audit</c> has its words in both.</summary>
public sealed class CommandLineMessageFilesTests
{
    private static readonly string[] AuditRefusals =
    [
        "ContractNotSupported", "ContractNotReadable.NOT_OPENAPI", "ContractNotReadable.TOO_LARGE", "ContractNotReadable.ALIASES",
        "ContractNotReadable.DUPLICATE_KEY", "MicrocksUnavailable", "ImportedApiNotFound", "FileError", "GenerationImpossible",
        "usage.source-not-supported", "usage.microcks-api", "usage.address", "usage.description", "report.written",
        "audit.heading", "audit.finding", "audit.summary", "audit.level.error", "audit.level.warning", "option.contract",
        "option.sarif", "option.language", "option.microcks-url", "option.microcks-client-id", "option.microcks-client-secret-file",
        "option.microcks-token-url",
    ];

    [Fact]
    public void Both_languages_hold_the_same_keys()
    {
        Assert.Equal(
            MessageBundle.ForCommandLine(Language.English).Keys.Order(StringComparer.Ordinal),
            MessageBundle.ForCommandLine(Language.French).Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void Every_refusal_and_word_of_the_audit_command_has_its_message(string tag)
    {
        var bundle = MessageBundle.ForCommandLine(tag == "fr" ? Language.French : Language.English);

        Assert.Empty(AuditRefusals.Except(bundle.Keys));
    }

    [Fact]
    public void A_usage_text_is_read_as_the_file_writes_it_and_a_message_as_a_pattern()
    {
        var french = MessageBundle.ForCommandLine(Language.French);

        Assert.Equal("Le contrat d'entrée : un chemin de fichier, ou microcks:<nom de l'API>:<version> pour une API importée dans Microcks.", french.Raw("option.contract"));
        Assert.Equal("le contrat déclare deux fois l'opération GET", french.Text("DuplicateOperation", "GET"));
        Assert.Equal("unknown-key", french.Raw("unknown-key"));
    }
}
