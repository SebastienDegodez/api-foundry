using System.Diagnostics;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The links (E3.4) and the transitions (E3.5, §14) a team space declares in <c>.foundry/dictionaries/links.yaml</c> and
/// <c>transitions.yaml</c>: entries in file order, a value that is not a text read as empty; no file, a broken, too large,
/// linked, foreign file, a folder or a named pipe reads as none at once (§11 Isolation); neither is a value dictionary.
/// </summary>
public sealed class FileSystemTeamDeclarationsTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    [Fact]
    public void Reads_each_link_with_its_parameters_in_file_order()
    {
        Write("links.yaml", """
            links:
              - operation: POST /orders/{orderId}/payments
                target: GET /payments/{paymentId}
                parameters:
                  paymentId: $response.body#/paymentId
                  at: 12
              - operation: POST /orders
                target: [not, a, text]
                parameters:
                  orderId: {nested: value}
              - operation: POST /carts
            """);

        var links = Links().Links(Payments);

        Assert.Equal(3, links.Count);
        Assert.Equal(("POST /orders/{orderId}/payments", "GET /payments/{paymentId}"), (links[0].Operation, links[0].Target));
        Assert.Equal([new("paymentId", "$response.body#/paymentId"), new("at", "12")], links[0].Parameters!.ToList<KeyValuePair<string, string?>>());
        Assert.Equal(("POST /orders", ""), (links[1].Operation, links[1].Target));
        Assert.Equal([new("orderId", "")], links[1].Parameters!.ToList<KeyValuePair<string, string?>>());
        Assert.Equal(("POST /carts", ""), (links[2].Operation, links[2].Target));
        Assert.Empty(links[2].Parameters!);
    }

    [Fact]
    public void No_file_a_broken_one_a_too_large_one_or_one_linked_reads_as_no_link()
    {
        Assert.Empty(Links().Links(Payments));

        Write("links.yaml", "links: [\n");
        Assert.Empty(Links().Links(Payments));

        const string One = "links:\n  - {operation: POST /a, target: GET /b, parameters: {p: e}}\n#";
        Write("links.yaml", One + new string('x', 1_048_576 - One.Length));
        Assert.Single(Links().Links(Payments));
        Write("links.yaml", One + new string('x', 1_048_577 - One.Length));
        Assert.Empty(Links().Links(Payments));

        var outside = Path.Combine(directory, "links.yaml");
        File.WriteAllText(outside, "links:\n  - operation: POST /a\n    target: GET /b\n    parameters:\n      p: e\n");
        var file = Path.Combine(Dictionaries(), "links.yaml");
        File.Delete(file);
        File.CreateSymbolicLink(file, outside);
        Assert.Empty(Links().Links(Payments));

        var inside = Path.Combine(Dictionaries(), "declared.txt");
        File.Copy(outside, inside);
        File.Delete(file);
        File.CreateSymbolicLink(file, inside);
        Assert.Empty(Links().Links(Payments));
    }

    [Fact]
    public async Task A_named_pipe_or_a_folder_reads_as_no_link_at_once()
    {
        Directory.CreateDirectory(Path.Combine(Dictionaries(), "links.yaml"));
        Assert.Empty(Links().Links(Payments));
        Directory.Delete(Path.Combine(Dictionaries(), "links.yaml"));
        Assert.SkipUnless(Mkfifo(Path.Combine(Dictionaries(), "links.yaml")) == 0, "mkfifo is available");

        var links = await Task.Run(() => Links().Links(Payments), TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);

        Assert.Empty(links);
    }

    [Fact]
    public void Reads_each_transition_in_file_order()
    {
        Write("transitions.yaml", """
            transitions:
              - field: status
                from: PENDING
                to: PAID
              - field: status
                from: [not, a, text]
                to: 12
              - field: status
            """);

        Assert.Equal(
            [new("status", "PENDING", "PAID"), new("status", "", "12"), new("status", "", "")],
            Transitions().Transitions(Payments));
    }

    [Fact]
    public void No_file_a_broken_one_a_too_large_one_a_linked_one_or_a_folder_reads_as_no_transition()
    {
        Assert.Empty(Transitions().Transitions(Payments));

        Write("transitions.yaml", "transitions: [\n");
        Assert.Empty(Transitions().Transitions(Payments));

        const string One = "transitions:\n  - {field: status, from: PENDING, to: PAID}\n#";
        Write("transitions.yaml", One + new string('x', 1_048_576 - One.Length));
        Assert.Single(Transitions().Transitions(Payments));
        Write("transitions.yaml", One + new string('x', 1_048_577 - One.Length));
        Assert.Empty(Transitions().Transitions(Payments));

        var outside = Path.Combine(directory, "transitions.yaml");
        File.WriteAllText(outside, "transitions:\n  - {field: status, from: PENDING, to: PAID}\n");
        var file = Path.Combine(Dictionaries(), "transitions.yaml");
        File.Delete(file);
        File.CreateSymbolicLink(file, outside);
        Assert.Empty(Transitions().Transitions(Payments));

        File.Delete(file);
        Directory.CreateDirectory(file);
        Assert.Empty(Transitions().Transitions(Payments));
    }

    [Fact]
    public void A_folder_whose_real_path_leaves_the_team_space_reads_as_no_transition_nor_link()
    {
        var elsewhere = Directory.CreateDirectory(Path.Combine(directory, "elsewhere")).FullName;
        File.WriteAllText(Path.Combine(elsewhere, "transitions.yaml"), "transitions:\n  - {field: status, from: PENDING, to: PAID}\n");
        File.WriteAllText(Path.Combine(elsewhere, "links.yaml"), "links:\n  - {operation: POST /a, target: GET /b, parameters: {p: e}}\n");
        var foundry = Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry")).FullName;
        Directory.CreateSymbolicLink(Path.Combine(foundry, "dictionaries"), elsewhere);

        Assert.Empty(Transitions().Transitions(Payments));
        Assert.Empty(Links().Links(Payments));
    }

    [Fact]
    public void Each_team_space_reads_its_own_declarations_only()
    {
        Write("transitions.yaml", "transitions:\n  - {field: status, from: PENDING, to: PAID}\n");

        Assert.Single(Transitions().Transitions(Payments));
        Assert.Empty(Transitions().Transitions(new TeamSpaceId("claims-team")));
    }

    [Fact]
    public void The_links_and_the_transitions_are_no_value_dictionary()
    {
        Write("links.yaml", "links: []\n");
        Write("transitions.yaml", "transitions: []\n");
        Write("cities.csv", "city\nParis\n");

        var folder = new FileSystemTeamFolder(directory);

        Assert.Equal([new DictionaryName("cities.csv")], folder.Dictionaries(Payments));
        Assert.Null(folder.DictionaryText(Payments, new DictionaryName("links.yaml")));
        Assert.Null(folder.DictionaryText(Payments, new DictionaryName("transitions.yaml")));
    }

    [Theory]
    [InlineData("Links")]
    [InlineData("Transitions")]
    public void A_team_space_is_required(string member)
    {
        Action call = member == "Links" ? () => Links().Links(null!) : () => Transitions().Transitions(null!);

        Assert.Throws<ArgumentNullException>("teamSpaceId", call);
    }

    [Fact]
    public async Task Links_and_transitions_are_read_asynchronously_in_file_order_and_missing_ones_read_as_none()
    {
        Assert.Empty(await Links().LinksAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await Transitions().TransitionsAsync(Payments, TestContext.Current.CancellationToken));

        Write("links.yaml", """
            links:
              - operation: POST /orders/{orderId}/payments
                target: GET /payments/{paymentId}
                parameters:
                  paymentId: $response.body#/paymentId
              - operation: POST /carts
            """);
        Write("transitions.yaml", """
            transitions:
              - field: status
                from: PENDING
                to: PAID
              - field: status
            """);

        var links = await Links().LinksAsync(Payments, TestContext.Current.CancellationToken);
        Assert.Equal(2, links.Count);
        Assert.Equal(("POST /orders/{orderId}/payments", "GET /payments/{paymentId}"), (links[0].Operation, links[0].Target));
        Assert.Equal([new("paymentId", "$response.body#/paymentId")], links[0].Parameters!.ToList<KeyValuePair<string, string?>>());
        Assert.Equal(("POST /carts", ""), (links[1].Operation, links[1].Target));
        Assert.Equal(
            [new("status", "PENDING", "PAID"), new("status", "", "")],
            await Transitions().TransitionsAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_named_pipe_or_a_folder_reads_as_no_link_asynchronously_at_once()
    {
        Directory.CreateDirectory(Path.Combine(Dictionaries(), "links.yaml"));
        Assert.Empty(await Links().LinksAsync(Payments, TestContext.Current.CancellationToken));
        Directory.Delete(Path.Combine(Dictionaries(), "links.yaml"));
        Assert.SkipUnless(Mkfifo(Path.Combine(Dictionaries(), "links.yaml")) == 0, "mkfifo is available");

        var links = await Links().LinksAsync(Payments, TestContext.Current.CancellationToken).AsTask()
            .WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);

        Assert.Empty(links);
    }

    [Fact]
    public async Task A_team_space_is_required_by_the_asynchronous_members()
    {
        var links = await Assert.ThrowsAsync<ArgumentNullException>(() => Links().LinksAsync(null!, TestContext.Current.CancellationToken).AsTask());
        var transitions = await Assert.ThrowsAsync<ArgumentNullException>(() => Transitions().TransitionsAsync(null!, TestContext.Current.CancellationToken).AsTask());

        Assert.Equal("teamSpaceId", links.ParamName);
        Assert.Equal("teamSpaceId", transitions.ParamName);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private static int Mkfifo(string path)
    {
        try
        {
            using var process = Process.Start("mkfifo", [path]);
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return -1;
        }
    }

    private FileSystemTeamLinks Links() => new(directory);

    private FileSystemTeamTransitions Transitions() => new(directory);

    private string Dictionaries() => Directory.CreateDirectory(Path.Combine(directory, "payments-team", ".foundry", "dictionaries")).FullName;

    private void Write(string name, string content) => File.WriteAllText(Path.Combine(Dictionaries(), name), content);
}
