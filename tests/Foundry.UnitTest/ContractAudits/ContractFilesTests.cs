using System.Text;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>The contract files and the addresses the command line reads, as the Java command line reads them (FileContractSource, HttpAddress).</summary>
public sealed class ContractFilesTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-contract-files-").FullName;

    [Fact]
    public void A_contract_is_named_after_its_file_and_read_from_the_working_directory()
    {
        File.WriteAllText(Path.Combine(directory, "order.yaml"), "openapi: 3.0.3\n");

        var document = new ContractFiles(directory).Read("order.yaml");

        Assert.Equal("order.yaml", document.Name);
        Assert.Equal("openapi: 3.0.3\n", document.Content);
    }

    [Fact]
    public void A_byte_order_mark_stays_in_the_text_as_Java_leaves_it()
    {
        File.WriteAllBytes(Path.Combine(directory, "bom.yaml"), [.. Encoding.UTF8.GetPreamble(), .. "a: 1\n"u8.ToArray()]);

        Assert.Equal("﻿a: 1\n", new ContractFiles(directory).Read("bom.yaml").Content);
    }

    [Fact]
    public void A_file_that_is_not_UTF_8_a_folder_and_a_missing_file_are_refused_with_their_path()
    {
        File.WriteAllBytes(Path.Combine(directory, "latin1.yaml"), [0x61, 0xE9, 0x0A]);
        Directory.CreateDirectory(Path.Combine(directory, "folder"));
        var files = new ContractFiles(directory);

        foreach (var path in new[] { "latin1.yaml", "folder", "missing.yaml", "bad\0name" })
        {
            Assert.Equal(path, Assert.Throws<FileRefusedException>(() => files.Read(path)).Message);
        }
    }

    [Fact]
    public void A_report_is_written_in_UTF_8_without_a_byte_order_mark_and_refused_in_a_missing_folder()
    {
        var files = new ContractFiles(directory);

        files.Write("report.sarif", "é\n");

        Assert.Equal([0xC3, 0xA9, 0x0A], File.ReadAllBytes(Path.Combine(directory, "report.sarif")));
        Assert.Equal("nowhere/report.sarif", Assert.Throws<FileRefusedException>(() => files.Write("nowhere/report.sarif", "x")).Message);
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
