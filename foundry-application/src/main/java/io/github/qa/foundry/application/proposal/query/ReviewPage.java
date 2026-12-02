package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import java.net.URI;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.util.Objects;

/**
 * The address of Foundry's review page, as configured for the deployment: a
 * pull request links each breaking change to its review there (E1.20), never to
 * an address a request named.
 */
public record ReviewPage(URI address) {
   public ReviewPage {
      Objects.requireNonNull(address, "address");
   }

   /** {@code <address>?proposal=<id>#<operation> <item name>}, encoded. */
   public String linkTo(ProposalId proposal, ReviewItemKey key) {
      return address + "?proposal=" + encoded(proposal.value()) + "#"
            + encoded(key.operation().value() + " " + key.itemName().value());
   }

   private static String encoded(String text) {
      return URLEncoder.encode(text, StandardCharsets.UTF_8).replace("+", "%20");
   }
}
