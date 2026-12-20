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
    public void The_SDK_tab_reads_Kiota_at_its_pinned_version_with_the_packages_of_the_csharp_client()
    {
        var pinned = new PinnedKiota();

        var generator = new ReadClientGeneratorUseCase(pinned).Handle(new ReadClientGeneratorQuery());

        Assert.Equal(("Kiota", pinned.Generator().Version.Value), (generator.Generator, generator.Version));
        var language = Assert.Single(generator.Languages);
        Assert.Equal("csharp", language.Language);
        Assert.Equal(pinned.PackagesOf(ClientLanguage.CSharp), language.Packages);
        Assert.Throws<ArgumentNullException>(() => new ReadClientGeneratorUseCase(pinned).Handle(null!));
    }
}
