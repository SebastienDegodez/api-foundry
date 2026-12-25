using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The rules of the generation of a typed client (EP-004-S02) the scenarios of api-client-generation.feature do not reach:
/// what each value refuses before anything is generated, and the generator the « SDK » tab reads.
/// </summary>
public sealed class ClientGenerationRulesTests
{
    [Fact]
    public void A_language_is_refused_without_a_text() =>
        Assert.Throws<ArgumentNullException>(() => ClientLanguage.Of(null!));

    // A client is generated in Python and in Java, an SDK repository (EP-007) is not: .NET alone is.
    [Theory]
    [InlineData("python", true, false)]
    [InlineData("java", true, false)]
    [InlineData(" CSharp ", true, true)]
    [InlineData("go", false, false)]
    public void An_SDK_repository_is_not_given_in_every_language_a_client_is_generated_in(string language, bool client, bool sdk)
    {
        Assert.Equal(client ? null : ["csharp", "python", "java"], DeliveredInstead(() => ClientLanguage.Of(language)));
        Assert.Equal(sdk ? null : ["csharp"], DeliveredInstead(() => ClientLanguage.OfSdk(language)));
    }

    // A language delivered without a naming of its own would write in the folder of another.
    [Fact]
    public void Each_language_delivered_has_its_own_folder_of_clients() =>
        Assert.Equal(ClientLanguage.Delivered.Count, ClientLanguage.Delivered.Select(language => ClientName.Of(new ApiName("acme-payments"), language).Root).Distinct().Count());

    // The words of the Java language (JLS, §3.9 and §3.10), then those Kiota keeps for the code it writes: Kiota writes the package of each in a folder « escaped ».
    [Theory]
    [InlineData("abstract assert boolean break byte case catch char class const continue default do double else enum extends final finally float for goto if implements import instanceof int interface long native new package private protected public return short static strictfp super switch synchronized this throw throws transient try void volatile while true false null")]
    [InlineData("baserequestbuilder bigdecimal collection equals finalize getclass hashmap inputstream map multipartbody notify notifyall object objects tostring wait")]
    public void Each_name_Java_or_Kiota_reserves_is_prefixed_in_the_package_of_a_Java_client(string reserved) =>
        Assert.All(reserved.Split(' '), word => Assert.Equal("generated.api" + word, ClientName.Of(new ApiName(word), ClientLanguage.Java).Namespace));

    private static string[]? DeliveredInstead(Func<ClientLanguage> asked) =>
        (Record.Exception(() => { asked(); }) as ClientLanguageNotAvailableException)?.Delivered.Select(language => language.Value).ToArray();

    [Theory]
    [InlineData("---")]
    [InlineData("« »")]
    public void An_API_whose_name_holds_no_letter_nor_digit_has_no_client_name(string api)
    {
        var refused = Assert.Throws<ClientNameUnderivableException>(() => ClientName.Of(new ApiName(api)));
        Assert.Equal(new ApiName(api), refused.Api);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_version_of_the_generator_is_refused(string version) =>
        Assert.ThrowsAny<ArgumentException>(() => GeneratorVersion.Of(version));

    [Fact]
    public void The_SDK_tab_reads_Kiota_at_its_pinned_version_with_the_packages_of_the_client_of_each_language()
    {
        var pinned = new PinnedKiota();

        var generator = new ReadClientGeneratorUseCase(pinned, new PublishedKiotaProof(_ => null), TimeSpan.FromDays(7), TimeProvider.System).Handle(new ReadClientGeneratorQuery());

        Assert.Equal(("Kiota", pinned.Generator().Version.Value), (generator.Generator, generator.Version));
        Assert.Equal(ClientLanguage.Delivered.Select(language => language.Value), generator.Languages.Select(language => language.Language));
        Assert.All(generator.Languages, language => Assert.Equal(pinned.PackagesOf(ClientLanguage.Of(language.Language)), language.Packages));
        Assert.Throws<ArgumentNullException>(() => new ReadClientGeneratorUseCase(pinned, new PublishedKiotaProof(_ => null), TimeSpan.FromDays(7), TimeProvider.System).Handle(null!));
    }

    [Theory]
    [InlineData("", 12)]
    [InlineData(" ", 12)]
    [InlineData("order-api-1.3", 0)]
    [InlineData("order-api-1.3", -1)]
    public void A_reference_contract_has_a_name_and_at_least_one_verified_example(string name, int examples) =>
        Assert.ThrowsAny<ArgumentException>(() => new ReferenceContract(name, examples));

    [Fact]
    public void A_proof_proves_only_the_version_it_ran_and_needs_the_version_pinned()
    {
        var proof = new GeneratorProof(GeneratorVersion.Of("1.40.0"), new ProofRun(DateTimeOffset.UnixEpoch, new ReferenceContract("order-api-1.3", 12)));

        Assert.True(proof.Proves(new PinnedGenerator(GeneratorVersion.Of("1.40.0+baf6a48"))));
        Assert.False(proof.Proves(new PinnedGenerator(GeneratorVersion.Of("1.41.0"))));
        Assert.Throws<ArgumentNullException>(() => proof.Proves(null!));
    }

    // .NET was offered before its first proof; Python and Java wait for theirs.
    [Theory]
    [InlineData("csharp", true)]
    [InlineData("python", false)]
    [InlineData("java", false)]
    public void A_language_is_offered_once_proved_and_NET_before_too(string language, bool withoutProof)
    {
        var proof = new GeneratorProof(GeneratorVersion.Of("1.40.0"), new ProofRun(DateTimeOffset.UnixEpoch, new ReferenceContract("order-api-1.3", 12)));

        Assert.True(ClientLanguage.Of(language).IsOfferedWith(proof));
        Assert.Equal(withoutProof, ClientLanguage.Of(language).IsOfferedWith(null));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"language\": \"python\", \"version\": \"1.40.0\"}")]
    [InlineData("{\"version\": \"1.40.0\", \"provedAt\": \"2026-12-08T06:00:00Z\", \"contract\": \"order-api-1.3\", \"examples\": 12}")]
    [InlineData("{\"language\": \"python\", \"version\": \"1.40.0\", \"provedAt\": \"hier\", \"contract\": \"order-api-1.3\", \"examples\": 12}")]
    [InlineData("{\"language\": \"python\", \"version\": \"1.40.0\", \"provedAt\": \"2026-12-08T06:00:00Z\", \"contract\": \"order-api-1.3\", \"examples\": 0}")]
    public void A_record_of_proof_it_cannot_read_is_no_proof(string record) =>
        Assert.Null(new PublishedKiotaProof(_ => new MemoryStream(System.Text.Encoding.UTF8.GetBytes(record))).LastOf(ClientLanguage.Python));

    [Fact]
    public void A_build_without_record_carries_no_proof() =>
        Assert.All(ClientLanguage.Delivered, language => Assert.Null(new PublishedKiotaProof().LastOf(language)));
}
