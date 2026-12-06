using System.Net;
using Foundry.Infrastructure.Ai;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>The body of an AI endpoint's answer, read up to its bound (E4.5): beyond it, nothing more is read and the body is none.</summary>
public sealed class BoundedBodyTests
{
    private static readonly CancellationToken Cancellation = TestContext.Current.CancellationToken;

    [Fact]
    public async Task ABodyWithinItsBoundIsReadWhole()
    {
        using var stream = new MemoryStream("{\"1\":2}\n"u8.ToArray());

        Assert.Equal("{\"1\":2}\n"u8.ToArray(), await BoundedBody.ReadAsync(stream, 8, Cancellation));
    }

    [Fact]
    public async Task ABodyBeyondItsBoundIsNoneAndItsReadingStops()
    {
        using var stream = new CountingStream(new MemoryStream(new byte[100_000]));

        Assert.Null(await BoundedBody.ReadAsync(stream, 8, Cancellation));
        Assert.True(stream.BytesRead <= 8 + 1 + 8192, "read " + stream.BytesRead);
    }

    [Fact]
    public async Task ABodyCutByAnErrorIsNone() => Assert.Null(await BoundedBody.ReadAsync(new BrokenStream(), 8, Cancellation));

    [Fact]
    public async Task OnlyA200HasABodyReadAndALongOneByItsAnnouncedLengthIsNeverRead()
    {
        using var ok = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent("{\"1\":2}"u8.ToArray()) };
        using var quota = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new ByteArrayContent("{}"u8.ToArray()) };
        using var redirect = new HttpResponseMessage(HttpStatusCode.Found) { Content = new ByteArrayContent("{\"1\":2}"u8.ToArray()) };
        using var announcedLong = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[20]) };

        Assert.Equal("{\"1\":2}"u8.ToArray(), await BoundedBody.ReadAsync(ok, 16, Cancellation));
        Assert.Null(await BoundedBody.ReadAsync(quota, 16, Cancellation));
        Assert.Null(await BoundedBody.ReadAsync(redirect, 16, Cancellation));
        Assert.Null(await BoundedBody.ReadAsync(announcedLong, 16, Cancellation));
    }

    /// <summary>A stream that counts what is asked of it.</summary>
    private sealed class CountingStream(Stream inner) : Stream
    {
        public long BytesRead { get; private set; }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => inner.Length;

        public override long Position { get => inner.Position; set => throw new NotSupportedException(); }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => Counted(inner.Read(buffer, offset, count));

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Counted(await inner.ReadAsync(buffer, cancellationToken));

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }

        private int Counted(int count)
        {
            BytesRead += count;
            return count;
        }
    }

    /// <summary>A body whose connection is reset after its first bytes.</summary>
    private sealed class BrokenStream : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("reset");

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            throw new IOException("reset");

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
