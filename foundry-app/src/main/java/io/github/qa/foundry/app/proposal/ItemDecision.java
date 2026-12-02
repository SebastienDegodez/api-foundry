package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.OperationKey;
import jakarta.ws.rs.BadRequestException;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The item a person decides on, as JSON: its operation and its name, and the
 * reason they give, if any. Who decides is never read from the body: it is the
 * signed-in user.
 */
public record ItemDecision(String operation, String itemName, String reason) {
   /** The decided item; a body without it is a bad request (400). */
   static ReviewItemKey keyOf(ItemDecision decision) {
      ItemDecision named = Optional.ofNullable(decision)
            .filter(body -> Stream.of(body.operation(), body.itemName()).allMatch(ItemDecision::given))
            .orElseThrow(() -> new BadRequestException("operation and itemName are required"));
      return new ReviewItemKey(new OperationKey(named.operation()), new ItemName(named.itemName()));
   }

   DecisionReason decisionReason() {
      return new DecisionReason(Optional.ofNullable(reason).orElse(""));
   }

   private static boolean given(String text) {
      return text != null && !text.isBlank();
   }
}
