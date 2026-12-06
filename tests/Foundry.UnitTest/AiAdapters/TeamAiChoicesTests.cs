using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>The AI each team space chose, read from the key <c>ai</c> of its own <c>.foundry/config.yaml</c> (E4.5).</summary>
public sealed class TeamAiChoicesTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-ai-choice-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Theory]
    [InlineData("ai: copilot-cli\n", "copilot-cli")]
    [InlineData("seed: 42\nai: openai\nprLanguage: fr\n", "openai")]
    [InlineData("ai: \"openai\"\n", "openai")]
    public void TheProviderTheTeamNamedIsItsChoice(string configuration, string provider)
    {
        Write(configuration);

        Assert.Equal(new AiProvider(provider), Choices().AiProviderOf(Payments));
    }

    [Theory]
    [InlineData("ai: none\n")]
    [InlineData("seed: 42\n")]
    [InlineData("")]
    [InlineData("ai:\n")]
    [InlineData("ai: Not A Provider\n")]
    [InlineData("ai: [openai]\n")]
    [InlineData("ai: openai: nested: [broken\n")]
    public void ATeamThatNamesNoUsableProviderAllowsNoAi(string configuration)
    {
        Write(configuration);

        Assert.Null(Choices().AiProviderOf(Payments));
    }

    [Fact]
    public void ATeamWithoutFolderOrFileAllowsNoAi()
    {
        Assert.Null(Choices().AiProviderOf(new TeamSpaceId("unknown-team")));
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value, ".foundry"));
        Assert.Null(Choices().AiProviderOf(Payments));
    }

    [Fact]
    public void AConfigurationThatIsNotUtf8TextAllowsNoAi()
    {
        Write("");
        File.WriteAllBytes(Path.Combine(directory, Payments.Value, ".foundry", "config.yaml"), [0x61, 0x69, 0x3A, 0x20, 0xFF, 0xFE, 0x0A]);

        Assert.Null(Choices().AiProviderOf(Payments));
    }

    [Fact]
    public void AConfigurationLinkedToAnotherTeamsFileIsNotRead()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        var other = new TeamSpaceId("claims-team");
        var otherFile = Path.Combine(directory, other.Value, ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(otherFile)!);
        File.WriteAllText(otherFile, "ai: openai\n");
        Write("");
        var own = Path.Combine(directory, Payments.Value, ".foundry", "config.yaml");
        File.Delete(own);
        File.CreateSymbolicLink(own, otherFile);

        Assert.Null(Choices().AiProviderOf(Payments));
        Assert.Equal(new AiProvider("openai"), Choices().AiProviderOf(other));
    }

    [Fact]
    public void ARewrittenFileIsReadAgainAtEachCall()
    {
        Write("ai: openai\n");
        var choices = Choices();
        Assert.Equal(new AiProvider("openai"), choices.AiProviderOf(Payments));

        Write("ai: copilot-cli\n");

        Assert.Equal(new AiProvider("copilot-cli"), choices.AiProviderOf(Payments));
    }

    private FileSystemTeamFolder Choices() => new(directory);

    private void Write(string configuration)
    {
        var file = Path.Combine(directory, Payments.Value, ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, configuration);
    }
}
