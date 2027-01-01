using Foundry.Application.Design.Published;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Microcks;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// How long an answer of Microcks or of a forge may be (#1205): the contract of the HTTP API tells it as the longest text Foundry gives of what others
/// wrote. A longer one is no answer, as when the server does not answer: nothing is cut, nothing is invented.
/// </summary>
public sealed class LongestAnswerTest
{
    private const int Most = 20_000_000;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task An_answer_of_Microcks_is_read_up_to_its_limit()
    {
        using var server = new LocalAnswers(200, Json(Most));

        var read = await MicrocksOf(server).GetAsync("/api/services", TestContext.Current.CancellationToken);

        Assert.NotNull(read);
    }

    [Fact]
    public async Task A_longer_answer_of_Microcks_is_no_answer()
    {
        using var server = new LocalAnswers(200, Json(Most + 1));

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => MicrocksOf(server).GetAsync("/api/services", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_answer_of_a_forge_is_read_up_to_its_limit()
    {
        using var server = new LocalAnswers(200, Json(Most));

        var (_, text, _) = await AskAsync(server);

        Assert.Equal(Most, text.Length);
    }

    [Fact]
    public async Task A_longer_answer_of_a_forge_is_no_answer()
    {
        using var server = new LocalAnswers(200, Json(Most + 1));

        var refused = await Record.ExceptionAsync(() => AskAsync(server));

        Assert.True(ForgeHttp.Unanswered(refused!));
    }

    private static MicrocksReads MicrocksOf(LocalAnswers server) => new(new Uri(server.Address), Patience, new MicrocksServiceAccount(null, string.Empty, string.Empty));

    private static async Task<(int Status, string Text, Uri? Location)> AskAsync(LocalAnswers server)
    {
        using var request = ForgeHttp.Request(HttpMethod.Get, server.Address + "/repos", [], null);
        return await new ForgeHttp(Patience).SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>A JSON text of this many characters.</summary>
    private static string Json(int length) => $"\"{new string('a', length - 2)}\"";
}
