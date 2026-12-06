using System.Globalization;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.HarImport;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The identity Foundry acts as on GitHub: a GitHub App, its App ID and its RSA private key, read from a file mounted from
/// an existing Kubernetes Secret (PRD §11 Déploiement). The key is read once, when Foundry starts; a file that holds no
/// RSA private key in PEM (PKCS#1, as GitHub hands it out, or PKCS#8) stops the start with a message naming the path
/// only. The key never appears in <see cref="ToString"/> nor in any message. Signed with
/// <c>System.Security.Cryptography</c> only (RS256).
/// </summary>
public sealed partial class GitHubAppKey
{
    /// <summary>GitHub accepts an App token for at most ten minutes.</summary>
    private const long LifetimeSeconds = 540;

    /// <summary>Allows for a clock a little ahead of GitHub's.</summary>
    private const long ClockDriftSeconds = 60;

    /// <summary>Java's <c>Files.readString(file, US_ASCII)</c>: a byte past ASCII is a file it cannot read.</summary>
    private static readonly Encoding StrictAscii = Encoding.GetEncoding("us-ascii", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);

    private readonly string appId;

    /// <summary>The key in PKCS#8, imported anew for each signature: nothing disposable is held.</summary>
    private readonly byte[] pkcs8;

    private GitHubAppKey(string appId, byte[] pkcs8)
    {
        this.appId = appId;
        this.pkcs8 = pkcs8;
    }

    /// <summary>
    /// The App whose private key is the content of this file. <see cref="ArgumentException"/> when the App ID is not a
    /// number or the file holds no RSA private key; <see cref="IOException"/>, naming the path only, when the file cannot
    /// be read.
    /// </summary>
    public static GitHubAppKey FromFile(string? appId, string file)
    {
        if (appId is null || !Digits().IsMatch(PlainText.Strip(appId)))
        {
            throw new ArgumentException("The GitHub App ID must be a number: foundry.github-app.id");
        }
        string pem;
        try
        {
            pem = File.ReadAllText(file, StrictAscii);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // The path only: never the content.
            throw new IOException("Cannot read the GitHub App private key file " + file, unreadable);
        }
        return new GitHubAppKey(PlainText.Strip(appId), PrivateKey(pem, file));
    }

    /// <summary>
    /// A JSON Web Token signed with the App's key (RS256), valid for nine minutes from this instant: the App authenticates
    /// with it to find its installations.
    /// </summary>
    internal string Token(DateTimeOffset now)
    {
        var header = Base64Url.EncodeToString("{\"alg\":\"RS256\",\"typ\":\"JWT\"}"u8);
        var issued = now.ToUnixTimeSeconds() - ClockDriftSeconds;
        var claims = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
            "{\"iat\":" + issued.ToString(CultureInfo.InvariantCulture) + ",\"exp\":" + (issued + LifetimeSeconds).ToString(CultureInfo.InvariantCulture) + ",\"iss\":\"" + appId + "\"}"));
        var signed = header + "." + claims;
        return signed + "." + Base64Url.EncodeToString(Signature(signed));
    }

    /// <summary>Never the key.</summary>
    public override string ToString() => "GitHubAppKey[appId=" + appId + ", key=****]";

    private byte[] Signature(string content)
    {
        using var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(pkcs8, out _);
        return rsa.SignData(Encoding.ASCII.GetBytes(content), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    private static byte[] PrivateKey(string pem, string file)
    {
        var match = Pem().Match(pem);
        if (!match.Success)
        {
            throw NoKey(file);
        }
        try
        {
            var der = MimeBase64.Decode(match.Groups[2].Value);
            using var rsa = RSA.Create();
            if (match.Groups[1].Success)
            {
                rsa.ImportRSAPrivateKey(der, out _);
            }
            else
            {
                rsa.ImportPkcs8PrivateKey(der, out _);
            }
            return rsa.ExportPkcs8PrivateKey();
        }
        catch (Exception broken) when (broken is CryptographicException or FormatException)
        {
            // The path only: never the content, nor a parser's message about it.
            throw NoKey(file);
        }
    }

    private static ArgumentException NoKey(string file) =>
        new("The GitHub App private key file " + file + " holds no RSA private key");

    [GeneratedRegex("-----BEGIN (RSA )?PRIVATE KEY-----([A-Za-z0-9+/= \\t\\n\\x0B\\f\\r]+)-----END \\1?PRIVATE KEY-----")]
    private static partial Regex Pem();

    [GeneratedRegex("^[0-9]+\\z")]
    private static partial Regex Digits();
}
