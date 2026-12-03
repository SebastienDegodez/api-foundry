package io.github.qa.foundry.app.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.traffic.command.TrafficQueueFull;
import io.github.qa.foundry.application.traffic.command.TrafficReceptionSwitchedOff;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The answers of the OTLP receiver (E2.1, E2.5): each refusal of the use case
 * its HTTP status and retry delay, each HTTP status its gRPC code as OTLP asks,
 * a gRPC message percent-encoded.
 */
class OtlpAnswerTest {
   @Test
   void aFullQueueIsRetriedAfterASecondAndASwitchedOffTeamSpaceAfterAnHour() {
      OtlpAnswer full = OtlpReceiver.answer(new TrafficQueueFull());
      OtlpAnswer switchedOff = OtlpReceiver.answer(new TrafficReceptionSwitchedOff(new TeamSpaceId("paused-team")));

      assertEquals(List.of(429, 1L, 14), List.of(full.status(), full.retryAfterSeconds(), full.grpcCode()));
      assertEquals(List.of(503, 3600L, 14),
            List.of(switchedOff.status(), switchedOff.retryAfterSeconds(), switchedOff.grpcCode()));
   }

   @Test
   void eachRefusalHasTheGrpcCodeOtlpAsks() {
      assertEquals(List.of(0, 3, 16, 12, 4, 3, 8, 12, 14, 14),
            List.of(OtlpAnswer.accepted(), OtlpAnswer.badRequest("no"), OtlpAnswer.unauthorized(),
                  OtlpAnswer.notFound(), OtlpAnswer.timeout(), OtlpAnswer.lengthRequired(), OtlpAnswer.tooLarge(),
                  OtlpAnswer.unsupported(), OtlpAnswer.busy(), OtlpAnswer.unavailable()).stream()
                  .map(OtlpAnswer::grpcCode).toList());
   }

   @Test
   void aGrpcMessageIsPercentEncoded() {
      assertEquals("50%25 r%C3%A9ception", OtlpAnswer.percentEncoded("50% réception"));
   }
}
