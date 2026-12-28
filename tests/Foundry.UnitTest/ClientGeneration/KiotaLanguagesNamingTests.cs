using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The names of the client the scenarios of kiota-languages-client-generation.feature do not reach (FR-410): <see cref="TypeScriptClientNaming"/>,
/// <see cref="GoClientNaming"/>, <see cref="PhpClientNaming"/>, <see cref="RubyClientNaming"/> and <see cref="DartClientNaming"/>, and the
/// path of a <see cref="GoModule"/>.
/// </summary>
public sealed class KiotaLanguagesNamingTests
{
    // The names Kiota, run at the version pinned, fails on or writes elsewhere; in Go, those the language does not compile.
    [Theory]
    [InlineData("typescript", "baserequestbuilder break case catch class const continue debugger default do else enum error export extends false finally for function if import in instanceof multipartbody new null package return super switch this throw true try typeof var void while with")]
    [InlineData("go", "break default func interface select case defer go map struct chan else goto package switch const fallthrough if range type continue for import return var main internal vendor")]
    [InlineData("ruby", "baserequestbuilder alias and begin break case class def do else elsif end ensure false for if initialize module next nil not object_id objectid or redo rescue retry return self super then true undef unless until when while")]
    [InlineData("dart", "abstract as assert async await base baserequestbuilder bool break case catch class clone const continue covariant default deferred do double dynamic else enum export extends extension external factory false final finally for function get hide if implements import in index int interface is late library mixin new null of on operator override part required rethrow return sealed set show static stream string super switch sync this throw true try type typedef var void when while with yield")]
    public void A_name_the_language_or_Kiota_reserves_is_prefixed(string language, string reserved) =>
        Assert.All(reserved.Split(' '), word => Assert.StartsWith("api", Client(word, language).Value, StringComparison.Ordinal));

    [Theory]
    [InlineData("typescript", "instance of", "apiInstanceOf", "ApiInstanceOfClient")]
    [InlineData("typescript", "3ds", "api3ds", "Api3dsClient")]
    [InlineData("typescript", "ACME Payments", "acmePayments", "AcmePaymentsClient")]
    [InlineData("go", "3-ds", "api3ds", "Api3DsClient")]
    [InlineData("php", "class", "Class", "ClassClient")]
    [InlineData("php", "3ds", "Api3ds", "Api3dsClient")]
    [InlineData("ruby", "3-ds", "api_3_ds", "Api3DsClient")]
    [InlineData("dart", "ACME-Payments", "acme_payments", "AcmePaymentsClient")]
    public void The_package_and_the_class_are_written_as_the_language_writes_them(string language, string api, string package, string className) =>
        Assert.Equal((package, className), (Client(api, language).Value, Client(api, language).ClassName));

    [Fact]
    public void The_client_of_an_API_is_not_taken_for_that_of_another_of_the_same_package() =>
        Assert.Equal(("acme-payments", "Acme%20Payments"), (Client("acme-payments", "go").Contract, Client("Acme Payments", "go").Contract));

    [Fact]
    public void The_code_of_a_Go_client_imports_its_packages_by_the_module_of_the_project()
    {
        var client = Client("acme-payments", "go");

        Assert.Equal("internal/generated/acmepayments", client.Namespace);
        Assert.Equal("example.com/shop/internal/generated/acmepayments", client.NamespaceIn(new GoModule("example.com/shop")));
        Assert.Throws<GoModuleMissingException>(() => client.NamespaceIn(null));
    }

    [Fact]
    public void Another_language_names_its_client_without_the_Go_module() =>
        Assert.All(ClientLanguage.Delivered.Where(language => language != ClientLanguage.Go), language =>
        {
            var client = ClientName.Of(new ApiName("acme-payments"), language);
            Assert.Equal(client.Namespace, client.NamespaceIn(new GoModule("example.com/shop")));
            Assert.Equal(client.Namespace, client.NamespaceIn(null));
        });

    [Theory]
    [InlineData("checkout")]
    [InlineData("github.com/Acme/checkout-api/v2")]
    [InlineData("gopkg.in/acme/checkout.v1")]
    [InlineData("example.com/~sofia/shop_1")]
    public void The_path_of_a_Go_module_is_kept_as_written(string path) => Assert.Equal(path, new GoModule(path).Path);

    [Theory]
    [InlineData("")]
    [InlineData("--clean-output")]
    [InlineData("example.com/-x")]
    [InlineData("example.com//shop")]
    [InlineData("example.com/shop/")]
    [InlineData("example.com/my shop")]
    [InlineData("example.com/shop\n")]
    public void A_path_Go_refuses_is_no_module(string path) =>
        Assert.Equal("path", Assert.Throws<ArgumentException>(() => new GoModule(path)).ParamName);

    [Fact]
    public void A_Go_module_has_a_path() => Assert.Throws<ArgumentNullException>(() => new GoModule(null!));

    private static ClientName Client(string api, string language) => ClientName.Of(new ApiName(api), ClientLanguage.Of(language));
}
