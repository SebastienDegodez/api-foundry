namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;

/// <summary>Port of RevisedFileTest.java.</summary>
public sealed class RevisedFileTests
{
    private static readonly DocumentPath TestLogins = new(".foundry/dictionaries/test-logins.yaml");
    private static readonly DocumentPath PastryNames = new(".foundry/dictionaries/pastry-names.csv");

    [Fact]
    public void AFileNameWithoutExtensionOrWithSignsGitRefusesStillNamesABranch()
    {
        Assert.Equal("foundry/my-names-87428fc5",
            new RevisedFile(new DocumentPath("my names"), new FileRevision("", "a\n")).Branch().Value);
        Assert.Equal("foundry/iban-fr-v2-87428fc5",
            new RevisedFile(new DocumentPath(".foundry/dictionaries/iban-fr.v2.csv"), new FileRevision("", "a\n"))
                .Branch().Value);
    }

    [Fact]
    public void ARevisionThatChangesNothingIsRefused()
    {
        TeamFolderUnchangedException refused = Assert.Throws<TeamFolderUnchangedException>(
            () => new RevisedFile(PastryNames, new FileRevision("name\n", "name\n")));
        Assert.Equal(PastryNames, refused.Path);
    }

    [Fact]
    public void ItsCommitExpectsTheCurrentTextOnTheBase()
    {
        CommitFiles commit = new RevisedFile(PastryNames, new FileRevision("hello\n", "hello\nParis-Brest\n")).Commit();
        Assert.Equal([".foundry/dictionaries/pastry-names.csv"], commit.Files.Paths());
        Assert.Equal([new BaseFile(".foundry/dictionaries/pastry-names.csv",
            new BlobId("ce013625030ba8dba906f756967f9e9ca394464a"))], commit.Expected);
    }

    [Fact]
    public void ASecretInTheFileOrInThePullRequestTextBlocksTheChange()
    {
        RevisedFile token = Memory("customer.id:\n  - CUS-10001\n  - ghp_" + new string('a', 36) + "\n");
        RevisedFile clean = Memory("customer.id:\n  - CUS-10001\n  - CUS-20931\n");
        PullRequestText plain = new("Modifier .foundry/memory/customers.yaml", "Modifié dans Foundry");
        DeliveryBlockedException inFile = Assert.Throws<DeliveryBlockedException>(() => token.SecretCheck(plain));
        Assert.Throws<DeliveryBlockedException>(() => clean
            .SecretCheck(new PullRequestText("Modifier .foundry/memory/customers.yaml", "token AKIAABCDEFGHIJKLMNOP")));
        Assert.Equal([DeliveryCheck.NoSecret], inFile.Failed().Select(result => result.Check).ToList());
        Assert.Equal(CheckOutcome.Passed, clean.SecretCheck(plain).Outcome());
    }

    [Fact]
    public void ACredentialListedUnderItsKeyIsBlocked()
    {
        PullRequestText plain = new("Modifier .foundry/memory/customers.yaml", "Modifié dans Foundry");
        Assert.Throws<DeliveryBlockedException>(() => Memory("user.pwd:\n  - hunter2\n").SecretCheck(plain));
        Assert.Throws<DeliveryBlockedException>(() => Memory("# old\nuser.password: [hunter2, other]\n").SecretCheck(plain));
        Assert.Throws<DeliveryBlockedException>(() => Memory("authorization:\n- Bearer abc\n").SecretCheck(plain));
        Assert.Equal(CheckOutcome.Passed, Memory("user.pwd:\n  - <password>\n").SecretCheck(plain).Outcome());
        Assert.Equal(CheckOutcome.Passed, Memory("customer.id: [CUS-1, CUS-2]\n").SecretCheck(plain).Outcome());
    }

    [Fact]
    public void ACredentialInTestDataIsOnlyFlagged()
    {
        PullRequestText plain = new("Modifier .foundry/dictionaries/test-logins.yaml", "Modifié dans Foundry");
        CheckResult flow = Dictionary("user.password: [Test1234!]\n").SecretCheckOfTestData(plain);
        CheckResult listed = Dictionary("user.password:\n  - <password>\n  - Test1234!\n").SecretCheckOfTestData(plain);
        CheckResult header = Dictionary("authorization:\n  - Bearer abc\n").SecretCheckOfTestData(plain);
        Assert.Equal(CheckOutcome.Flagged, flow.Outcome());
        Assert.Equal(DeliveryCheck.NoSecret, flow.Check);
        Assert.Equal([new CheckFinding(FindingReason.SecretSuspected, TestLogins.Value, "password")], flow.Findings);
        Assert.Equal(flow.Findings, listed.Findings);
        Assert.Equal([new CheckFinding(FindingReason.SecretSuspected, TestLogins.Value, "authorization")], header.Findings);
        Assert.Equal(CheckOutcome.Passed,
            Dictionary("user.password:\n  - <password>\n  - ${PASSWORD}\n").SecretCheckOfTestData(plain).Outcome());
    }

    [Fact]
    public void ATokenInTestDataOrACredentialInItsPullRequestTextStillBlocksTheChange()
    {
        PullRequestText plain = new("Modifier .foundry/dictionaries/test-logins.yaml", "Modifié dans Foundry");
        RevisedFile token = Dictionary("deploy.key:\n  - ghp_" + new string('a', 36) + "\n");
        DeliveryBlockedException blocked = Assert.Throws<DeliveryBlockedException>(() => token.SecretCheckOfTestData(plain));
        Assert.Equal([new CheckFinding(FindingReason.SecretFound, TestLogins.Value, "github-token")],
            blocked.Failed()[0].Findings);
        Assert.Throws<DeliveryBlockedException>(() => Dictionary("user.password: [Test1234!]\n")
            .SecretCheckOfTestData(new PullRequestText("Modifier", "password: Test1234!")));
    }

    [Fact]
    public void TheStrictCheckBlocksACredentialEvenInADictionary()
    {
        PullRequestText plain = new("Modifier", "Modifié dans Foundry");
        DeliveryBlockedException blocked = Assert.Throws<DeliveryBlockedException>(
            () => Dictionary("user.pwd:\n  - <password>\n  - hunter2\n").SecretCheck(plain));
        Assert.Equal([new CheckFinding(FindingReason.SecretFound, TestLogins.Value, "password")],
            blocked.Failed()[0].Findings);
    }

    private static RevisedFile Dictionary(string revised) =>
        new(TestLogins, new FileRevision("user.password:\n  - <password>\n", revised));

    private static RevisedFile Memory(string revised) =>
        new(new DocumentPath(".foundry/memory/customers.yaml"), new FileRevision("customer.id:\n  - CUS-10001\n", revised));
}
