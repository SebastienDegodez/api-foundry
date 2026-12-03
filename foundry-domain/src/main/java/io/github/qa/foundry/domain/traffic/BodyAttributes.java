package io.github.qa.foundry.domain.traffic;

import java.util.List;

/**
 * Where a span carries the bodies of its exchange: OpenTelemetry's
 * {@code http.request.body.content} and {@code http.response.body.content},
 * then the aliases the team configured ({@code request_body},
 * {@code response_body}) (E2.2). Foundry reads them as they are: the sender
 * configures what it sends and masks it, Foundry filters nothing.
 */
public record BodyAttributes(AttributeNames request, AttributeNames response) {
   static final String REQUEST_BODY = "http.request.body.content";
   static final String RESPONSE_BODY = "http.response.body.content";

   /** OpenTelemetry's attributes alone: a team that configured no alias. */
   public static BodyAttributes standard() {
      return withAliases(List.of(), List.of());
   }

   /** OpenTelemetry's attributes, then these aliases, in their order. */
   public static BodyAttributes withAliases(List<String> requestAliases, List<String> responseAliases) {
      return new BodyAttributes(AttributeNames.of(REQUEST_BODY, requestAliases),
            AttributeNames.of(RESPONSE_BODY, responseAliases));
   }
}
