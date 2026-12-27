using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.IntegrationTest.Containers;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The issuers of the pipelines of Azure DevOps simulated by the shared Microcks of the run (PRD §11 Tests): their description, what
/// chooses an answer and the answers, linked from tests/Resources (<c>azure-devops-pipelines-issuer/*.yaml</c>). The organisation asked for
/// chooses the answer. Microcks publishes the public part of two keys made for the run, which sign the tokens here: the repository holds
/// no private key.
/// </summary>
internal static partial class PipelinesIssuerSimulation
{
    /// <summary>The organisation whose issuer describes itself and publishes a key.</summary>
    public const string Contoso = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913";

    /// <summary>An organisation that has no issuer: 404.</summary>
    public const string Unknown = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b914";

    /// <summary>The organisation whose issuer sends whoever asks to another of its addresses, which describes it rightly.</summary>
    public const string Moved = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b915";

    /// <summary>The organisation whose issuer is out of order: 503.</summary>
    public const string Down = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b916";

    /// <summary>Another organisation whose issuer describes itself and publishes a key.</summary>
    public const string Fabrikam = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b917";

    /// <summary>The keys published, each under its place, from 1, as identifier.</summary>
    private static readonly RSA[] Keys = [RSA.Create(2048), RSA.Create(2048)];

    public static ForgeSimulation Simulation { get; } = new("azure-devops-pipelines-issuer", "1.0",
        "azure-devops-pipelines-issuer/pipelines-issuer.yaml", "azure-devops-pipelines-issuer/pipelines-issuer-metadata.yaml", WithTheKeysOfTheRun());

    /// <summary>An organisation of this test alone, whose issuer publishes the first key once, then the second one alone.</summary>
    public static string ChangingItsKey() => OfItsOwn("7f3c1a52-0b8e-4d7a-9c56-");

    /// <summary>An organisation of this test alone, whose issuer is out of order the first time it is asked, then describes itself.</summary>
    public static string ComingBack() => OfItsOwn("7f3c1a52-0b8e-4d7a-9c57-");

    /// <summary>The address every issuer begins with, without a closing slash.</summary>
    public static string AddressOf(SharedInfrastructure infrastructure) => Simulation.Url(infrastructure).OriginalString.TrimEnd('/');

    /// <summary>The signature of the published key of this identifier.</summary>
    public static SigningCredentials SignedBy(int published) => Signed(Keys[published - 1], published);

    /// <summary>The signature of this key, under the identifier of the first one published.</summary>
    public static SigningCredentials Forged(RSA by) => Signed(by, 1);

    /// <summary>A signature by the shared secret made of the first public key, the confusion of algorithms of RFC 8725.</summary>
    public static SigningCredentials PublicKeyAsSecret() =>
        new(new SymmetricSecurityKey(Keys[0].ExportSubjectPublicKeyInfo()) { KeyId = "1" }, SecurityAlgorithms.HmacSha256);

    /// <summary>
    /// The token of a run of a pipeline of the organisation this issuer is the one of, as the ones seen in public: its audience is the fixed one, whatever it
    /// is asked for. Each claim is replaced by the ones given (removed when null), and it is signed by the first key unless <paramref name="credentials"/> are given.
    /// </summary>
    public static string TokenOf(string issuer, string repository, DateTimeOffset at, IReadOnlyDictionary<string, object?>? claims = null, SigningCredentials? credentials = null)
    {
        var all = new Dictionary<string, object?>
        {
            ["iss"] = issuer,
            ["aud"] = "api://AzureADTokenExchange",
            ["sub"] = "p://contoso/Payments/acme-payments-sdk-dotnet-regenerate",
            ["iat"] = at.ToUnixTimeSeconds(),
            ["nbf"] = at.ToUnixTimeSeconds(),
            ["exp"] = at.AddHours(1).ToUnixTimeSeconds(),
            ["org_id"] = issuer.Split('/')[^1],
            ["def_id"] = "1",
            ["rpo_id"] = repository,
            ["rpo_ref"] = "refs/heads/main",
        };
        foreach (var (name, value) in claims ?? new Dictionary<string, object?>())
        {
            all[name] = value;
        }

        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }
            .CreateToken(JsonSerializer.Serialize(all.Where(claim => claim.Value is not null).ToDictionary()), credentials ?? SignedBy(1));
    }

    private static SigningCredentials Signed(RSA key, int identifier) =>
        new(new RsaSecurityKey(key) { KeyId = identifier.ToString(System.Globalization.CultureInfo.InvariantCulture) }, SecurityAlgorithms.RsaSha256);

    private static string OfItsOwn(string kind) => kind + Guid.NewGuid().ToString("N")[..12];

    /// <summary>A copy of the answers, under the same name, that publishes the keys of the run in place of the ones written.</summary>
    private static string WithTheKeysOfTheRun()
    {
        var written = SharedInfrastructure.Simulation("azure-devops-pipelines-issuer/pipelines-issuer-examples.yaml");
        var copy = Path.Combine(Directory.CreateTempSubdirectory("azure-devops-pipelines-issuer-").FullName, Path.GetFileName(written));
        File.WriteAllText(copy, PublishedKey().Replace(File.ReadAllText(written), key =>
            key.Groups["before"].Value + Base64UrlEncoder.Encode(Keys[key.Groups["kid"].Value[0] - '1'].ExportParameters(false).Modulus)));
        return copy;
    }

    [GeneratedRegex(@"(?<before>kid: '(?<kid>[12])'\s+n: )\S+", RegexOptions.NonBacktracking | RegexOptions.ExplicitCapture)]
    private static partial Regex PublishedKey();
}
