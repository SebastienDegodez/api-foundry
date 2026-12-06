using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.UnitTest.Forges;

/// <summary>
/// The GitHub App's identity (E1.1, E1.5): its private key read from a mounted file, in PKCS#1 as GitHub hands it out or
/// in PKCS#8, and the token it signs to authenticate as the App. The key never shows. Ported 1:1 from GitHubAppKeyTest.java.
/// </summary>
public sealed class GitHubAppKeyTests : IDisposable
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-02T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

    private readonly RSA pair = RSA.Create(2048);
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("github-app-key-");

    public void Dispose()
    {
        pair.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public void Signs_a_token_of_the_App_valid_for_nine_minutes()
    {
        var token = GitHubAppKey.FromFile(" 123456 ", Pkcs1()).Token(Now).Split('.');

        var header = Decoded(token[0]);
        var claims = Decoded(token[1]);
        Assert.Equal("RS256", header.Path("alg").AsText());
        Assert.Equal("123456", claims.Path("iss").AsText());
        Assert.Equal(Now.ToUnixTimeSeconds() - 60, claims.Path("iat").AsLong(0));
        Assert.Equal(Now.ToUnixTimeSeconds() + 480, claims.Path("exp").AsLong(0));
        Assert.True(pair.VerifyData(Encoding.ASCII.GetBytes(token[0] + "." + token[1]), Base64Url.DecodeFromChars(token[2]),
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1), "signed with the App's key");
    }

    [Fact]
    public void Reads_the_same_key_in_PKCS1_and_in_PKCS8() =>
        Assert.Equal(GitHubAppKey.FromFile("123456", Pkcs1()).Token(Now), GitHubAppKey.FromFile("123456", Pkcs8()).Token(Now));

    [Fact]
    public void Refuses_a_file_without_an_RSA_key_naming_the_path_only()
    {
        var file = Write("broken.pem", "-----BEGIN RSA PRIVATE KEY-----\nc2VjcmV0\n-----END RSA PRIVATE KEY-----\n");
        var text = Write("text.pem", "a-secret-that-is-no-key");

        var broken = Assert.Throws<ArgumentException>(() => GitHubAppKey.FromFile("123456", file));
        var plain = Assert.Throws<ArgumentException>(() => GitHubAppKey.FromFile("123456", text));

        Assert.Contains(file, broken.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("c2VjcmV0", broken.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("a-secret-that-is-no-key", plain.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Refuses_an_App_ID_that_is_not_a_number()
    {
        var key = Pkcs1();

        Assert.Throws<ArgumentException>(() => GitHubAppKey.FromFile("my-app", key));
        Assert.Throws<ArgumentException>(() => GitHubAppKey.FromFile(null, key));
    }

    [Fact]
    public void Tells_a_file_it_cannot_read_by_its_path()
    {
        var absent = Path.Combine(folder.FullName, "absent.pem");

        var refusal = Assert.Throws<IOException>(() => GitHubAppKey.FromFile("123456", absent));

        Assert.Contains(absent, refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Never_shows_the_key() =>
        Assert.Equal("GitHubAppKey[appId=123456, key=****]", GitHubAppKey.FromFile("123456", Pkcs1()).ToString());

    [Fact]
    public void Never_shows_an_installation_token()
    {
        var token = new InstallationToken("ghs_secret");
        var installation = new Installation(1001, JsonTree.Read("{\"contents\":\"read\",\"pull_requests\":\"write\"}"));

        Assert.DoesNotContain("ghs_secret", token.ToString(), StringComparison.Ordinal);
        Assert.Equal("contents:write", installation.MissingWrite(["contents", "pull_requests"]));
        Assert.Null(installation.MissingWrite(["pull_requests"]));
    }

    private static JsonTree Decoded(string part) => JsonTree.Read(Encoding.UTF8.GetString(Base64Url.DecodeFromChars(part)));

    private string Pkcs1() => Pem("pkcs1.pem", "RSA PRIVATE KEY", pair.ExportRSAPrivateKey());

    private string Pkcs8() => Pem("pkcs8.pem", "PRIVATE KEY", pair.ExportPkcs8PrivateKey());

    private string Pem(string name, string type, byte[] key) =>
        Write(name, "-----BEGIN " + type + "-----\n" + Convert.ToBase64String(key, Base64FormattingOptions.InsertLineBreaks).Replace("\r\n", "\n", StringComparison.Ordinal)
            + "\n-----END " + type + "-----\n");

    private string Write(string name, string content)
    {
        var path = Path.Combine(folder.FullName, name);
        File.WriteAllText(path, content, Encoding.ASCII);
        return path;
    }
}
