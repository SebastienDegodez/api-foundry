using Foundry.Api.Traffic;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.Logging.Abstractions;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The answers of the OTLP receiver (E2.1, E2.5): each refusal of the use case its HTTP status and retry delay, each HTTP
/// status its gRPC code as OTLP asks, a gRPC message percent-encoded.
/// </summary>
public sealed class OtlpAnswerTest
{
    [Fact]
    public void A_full_queue_is_retried_after_a_second_and_a_switched_off_team_space_after_an_hour()
    {
        var full = OtlpReceiver.Answer(new TrafficQueueFullException(), NullLogger.Instance);
        var switchedOff = OtlpReceiver.Answer(new TrafficReceptionSwitchedOffException(new TeamSpaceId("paused-team")), NullLogger.Instance);

        Assert.Equal((429, 1L, 14), (full.Status, full.RetryAfterSeconds, full.GrpcCode()));
        Assert.Equal((503, 3600L, 14), (switchedOff.Status, switchedOff.RetryAfterSeconds, switchedOff.GrpcCode()));
    }

    [Fact]
    public void Each_refusal_has_the_grpc_code_otlp_asks()
    {
        Assert.Equal(
            [0, 3, 16, 12, 4, 3, 8, 12, 14, 14],
            new[]
            {
                OtlpAnswer.Accepted(), OtlpAnswer.BadRequest("no"), OtlpAnswer.Unauthorized(), OtlpAnswer.NotFound(),
                OtlpAnswer.Timeout(), OtlpAnswer.LengthRequired(), OtlpAnswer.TooLarge(), OtlpAnswer.Unsupported(),
                OtlpAnswer.Busy(), OtlpAnswer.Unavailable(),
            }.Select(answer => answer.GrpcCode()));
    }

    [Fact]
    public void An_export_Foundry_could_not_keep_is_retried_after_a_second_and_says_so()
    {
        var unavailable = OtlpAnswer.Unavailable();

        Assert.Equal((503, "Foundry could not keep the export: retry", 1L), (unavailable.Status, unavailable.Text, unavailable.RetryAfterSeconds));
    }

    [Fact]
    public void A_grpc_message_is_percent_encoded() =>
        Assert.Equal("50%25 r%C3%A9ception ~%7F", OtlpAnswer.PercentEncoded("50% réception ~\u007f"));
}
