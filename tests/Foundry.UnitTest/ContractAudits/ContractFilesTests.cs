using System.Text;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>The contract files and the addresses the command line reads.</summary>
public sealed class ContractFilesTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-contract-files-").FullName;

    [Fact]
    public async Task A_contract_is_named_after_its_file_and_read_from_the_working_directory()
    {
        File.WriteAllText(Path.Combine(directory, "order.yaml"), "openapi: 3.0.3\n");

        var document = await ContractFiles.ReadAsync(directory, "order.yaml", TestContext.Current.CancellationToken);

        Assert.Equal("order.yaml", document.Name);
        Assert.Equal("openapi: 3.0.3\n", document.Content);
    }

    [Fact]
    public async Task A_byte_order_mark_stays_in_the_text()
    {
        File.WriteAllBytes(Path.Combine(directory, "bom.yaml"), [.. Encoding.UTF8.GetPreamble(), .. "a: 1\n"u8.ToArray()]);

        Assert.Equal("﻿a: 1\n", (await ContractFiles.ReadAsync(directory, "bom.yaml", TestContext.Current.CancellationToken)).Content);
    }

    [Fact]
    public async Task A_file_that_is_not_UTF_8_a_folder_and_a_missing_file_are_refused_with_their_path()
    {
        File.WriteAllBytes(Path.Combine(directory, "latin1.yaml"), [0x61, 0xE9, 0x0A]);
        Directory.CreateDirectory(Path.Combine(directory, "folder"));
        foreach (var path in new[] { "latin1.yaml", "folder", "missing.yaml", "bad\0name" })
        {
            Assert.Equal(path, (await Assert.ThrowsAsync<FileRefusedException>(() => ContractFiles.ReadAsync(directory, path, TestContext.Current.CancellationToken))).Message);
        }
    }

    [Fact]
    public async Task A_report_is_written_in_UTF_8_without_a_byte_order_mark_and_refused_in_a_missing_folder()
    {
        await ContractFiles.WriteAsync(directory, "report.sarif", destination => destination.WriteAsync("é\n"u8.ToArray()).AsTask(), TestContext.Current.CancellationToken);

        Assert.Equal([0xC3, 0xA9, 0x0A], File.ReadAllBytes(Path.Combine(directory, "report.sarif")));
        Assert.Equal("nowhere/report.sarif", (await Assert.ThrowsAsync<FileRefusedException>(() => ContractFiles.WriteAsync(directory, "nowhere/report.sarif", _ => Task.CompletedTask, TestContext.Current.CancellationToken))).Message);
    }

    [Fact]
    public async Task A_command_cancelled_before_the_report_leaves_the_previous_one_as_it_was()
    {
        var path = Path.Combine(directory, "previous.sarif");
        await File.WriteAllTextAsync(path, "previous", TestContext.Current.CancellationToken);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ContractFiles.WriteAsync(directory, "previous.sarif", _ => Task.CompletedTask, new CancellationToken(true)));

        Assert.Equal("previous", await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("http://microcks:8080", true)]
    [InlineData("https://tools.example/microcks", true)]
    [InlineData("http://localhost:1", true)]
    [InlineData("ftp://microcks:8080", false)]
    [InlineData("HTTP://microcks", false)]
    [InlineData("http://", false)]
    [InlineData("microcks:8080", false)]
    [InlineData("not a url", false)]
    [InlineData("", false)]
    [InlineData("/relative/path", false)]
    public void An_address_is_an_absolute_http_or_https_one_with_a_host(string value, bool accepted)
    {
        Assert.Equal(accepted, HttpAddresses.Of(value) is not null);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
