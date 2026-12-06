using System.Security.Cryptography;
using System.Text;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// GitHub App private keys made for the tests, never committed: an RSA key is generated once per run and written to a
/// temporary file, in the PKCS#1 form GitHub hands out (<c>BEGIN RSA PRIVATE KEY</c>). Port of the Java <c>GitHubAppKeys</c>.
/// </summary>
internal static class GitHubAppKeys
{
    private static readonly Lazy<byte[]> Pkcs1 = new(() =>
    {
        using var rsa = RSA.Create(2048);
        return rsa.ExportRSAPrivateKey();
    });

    private static readonly Lazy<string> File1 = new(Write);

    /// <summary>A key file as GitHub hands it out, written once per run in the temporary folder.</summary>
    public static string Pkcs1File() => File1.Value;

    private static string Write()
    {
        var file = Path.Combine(Path.GetTempPath(), "github-app-" + Guid.NewGuid().ToString("N") + ".pem");
        File.WriteAllText(file, "-----BEGIN RSA PRIVATE KEY-----\n"
            + Convert.ToBase64String(Pkcs1.Value, Base64FormattingOptions.InsertLineBreaks).Replace("\r\n", "\n", StringComparison.Ordinal)
            + "\n-----END RSA PRIVATE KEY-----\n", Encoding.ASCII);
        return file;
    }
}
