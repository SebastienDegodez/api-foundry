using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The secret shapes a divergence withholds are those of the delivery checks (E1.10). Port of SecretShapesTest.java: the
/// Java test pins the expressions of both contexts equal literal by literal in their sources; the C# ports write them
/// differently (Java's ASCII <c>(?i)</c> is run on an ASCII-lowered copy here), so they are pinned equal by what they
/// find, one sample at least per shape, its placeholders and its near misses.
/// </summary>
public sealed class SecretShapesTests
{
    public static TheoryData<string> Samples =>
    [
        "-----BEGIN RSA PRIVATE KEY-----", "-----BEGIN PUBLIC KEY-----",
        "ghp_" + new string('a', 36), "ghp_" + new string('a', 35), "github_pat_" + new string('A', 22), "xghp_" + new string('a', 36),
        "AKIAIOSFODNN7EXAMPLE", "AKIAIOSFODNN7EXAMPLEX", "ASIA0123456789ABCDEF",
        "xoxb-1234567890", "xoxb-123", "sk_live_" + new string('0', 16), "rk_live_short",
        "AIza" + new string('b', 35), "AIza" + new string('b', 34),
        "eyJabcdefghi.eyJabcdefghi.abcdefghij", "eyJabc.eyJabc.abc",
        "Authorization: Bearer abc.def", "authorization = basic dXNlcg==", "AUTHORIZATION: <token>", "Authorization: ${TOKEN}",
        "password: hunter2", "pwd=true", "passwd: null", "Password = {{secret}}", "password: ****", "password: xxx",
        "password: changeme", "password: Example", "password: ...", "newPassword: s3cret",
        "client_secret: " + new string('a', 32), "client-secret=" + new string('f', 31), "CLIENT_SECRET: " + new string('A', 32),
        "x-api-key: " + new string('0', 32), "X-API-KEY = " + new string('9', 40), "x-api-key: " + new string('g', 32),
        "nothing to see", "",
    ];

    [Theory]
    [MemberData(nameof(Samples))]
    public void TheShapesAreThoseOfTheDeliveryChecks(string text)
    {
        var scanned = new ScannedText("sample", text);
        Assert.Equal(Enum.GetValues<SecretKind>().Any(kind => kind.IsIn(scanned)), SecretShapes.Shown(text));
    }

    [Fact]
    public void AJavaCaseInsensitiveKeyFoldsAsciiLettersOnly()
    {
        Assert.True(SecretShapes.Shown("X-Api-Key: " + new string('0', 32)));
        Assert.False(SecretShapes.Shown("x-api-\u212Aey: " + new string('0', 32)));
    }
}
