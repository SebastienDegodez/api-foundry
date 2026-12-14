using Foundry.Api.Workflows;
using Foundry.Application.Design;
using Microsoft.AspNetCore.Http;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// An uploaded Arazzo document the host cannot read whole (E3.8, §11 Données): a stream that fails while it is read is
/// refused <c>ArazzoNotReadable</c>, naming the document and why, never a server error. No route of the tests reaches it:
/// the form reader buffers every upload before the route reads it.
/// </summary>
public sealed class ArazzoUploadTest
{
    [Fact]
    public async Task A_document_whose_upload_fails_while_it_is_read_cannot_be_read()
    {
        var refused = await Assert.ThrowsAsync<ArazzoNotReadableException>(() =>
            ArazzoUpload.DocumentAsync(new FailingUpload("orders.arazzo.yaml"), TestContext.Current.CancellationToken));

        Assert.Equal(("orders.arazzo.yaml", "cannot be read"), (refused.Document, Assert.Single(refused.Findings)));
    }

    /// <summary>An upload of a few bytes whose stream fails as soon as it is read.</summary>
    private sealed class FailingUpload(string name) : IFormFile
    {
        public string ContentType => "application/yaml";

        public string ContentDisposition => "form-data; name=\"arazzo\"; filename=\"" + name + "\"";

        public IHeaderDictionary Headers => new HeaderDictionary();

        public long Length => 16;

        public string Name => "arazzo";

        public string FileName => name;

        public void CopyTo(Stream target) => throw new IOException("the upload is gone");

        public Task CopyToAsync(Stream target, CancellationToken cancellationToken = default) => throw new IOException("the upload is gone");

        public Stream OpenReadStream() => new FailingStream();
    }

    private sealed class FailingStream : MemoryStream
    {
        public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken) => throw new IOException("the upload is gone");

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => throw new IOException("the upload is gone");
    }
}
