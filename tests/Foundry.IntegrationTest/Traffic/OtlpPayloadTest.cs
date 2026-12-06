using System.Text;
using Foundry.Api.Traffic;
using Foundry.Application.Traffic;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The payload the reader parses (E2.1, §11 Innocuité), as Java's <c>OtlpRequest.payload</c>: the gzip header read at
/// once, as the <c>GZIPInputStream</c> constructor reads it, the body inflated only when asked, within its limit.
/// </summary>
public sealed class OtlpPayloadTest
{
    [Fact]
    public void A_gzip_body_is_inflated_when_asked_up_to_its_limit_and_refused_one_byte_past_it()
    {
        var content = Encoding.UTF8.GetBytes(new string('a', 1000));
        var gzip = OtlpExports.Gzip(content);

        Assert.Equal(content, OtlpRequest.Payload(gzip, gzip: true, inflationLimit: 1000)().ToArray());
        var pastTheLimit = OtlpRequest.Payload(gzip, gzip: true, inflationLimit: 999);
        Assert.Throws<PayloadTooLargeException>(() => pastTheLimit());
    }

    [Fact]
    public void A_body_that_is_not_gzip_is_refused_before_it_is_asked_for_as_java_reads_the_header_at_once()
    {
        Assert.Throws<InvalidDataException>(() => OtlpRequest.Payload("not gzip"u8.ToArray(), gzip: true, inflationLimit: 1 << 20));
        Assert.Throws<EndOfStreamException>(() => OtlpRequest.Payload([], gzip: true, inflationLimit: 1 << 20));
        Assert.Throws<InvalidDataException>(() => OtlpRequest.Payload([0x1f, 0x8b, 7, 0, 0, 0, 0, 0, 0, 0], gzip: true, inflationLimit: 1 << 20));
    }

    [Fact]
    public void A_gzip_header_with_its_name_comment_and_crc_is_read_and_a_wrong_crc_refused()
    {
        var gzip = OtlpExports.Gzip("{}"u8.ToArray());
        byte[] header = [0x1f, 0x8b, 8, 2 | 8 | 16, 0, 0, 0, 0, 0, 255, (byte)'n', 0, (byte)'c', 0];
        // The low 16 bits of the CRC32 of the header, as zlib computes it: 0xfe80, little-endian.
        byte[] flagged = [.. header, 0x80, 0xfe, .. gzip.AsSpan(10)];
        byte[] corrupt = [.. header, 0x81, 0xfe, .. gzip.AsSpan(10)];

        Assert.Equal("{}"u8.ToArray(), OtlpRequest.Payload(flagged, gzip: true, inflationLimit: 1 << 20)().ToArray());
        Assert.Throws<InvalidDataException>(() => OtlpRequest.Payload(corrupt, gzip: true, inflationLimit: 1 << 20));
    }
}
