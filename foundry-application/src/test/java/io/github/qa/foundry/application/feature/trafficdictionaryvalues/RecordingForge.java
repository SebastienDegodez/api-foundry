package io.github.qa.foundry.application.feature.trafficdictionaryvalues;

import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import java.net.URI;
import java.util.ArrayList;
import java.util.List;

/**
 * In-memory delivery port of the traffic dictionary values scenarios: it
 * records each pull request it opens. The GitHub adapter is proven against
 * GitHub simulated by Microcks in foundry-app.
 */
final class RecordingForge implements PullRequestForge {
   private final List<PullRequestDelivery> opened = new ArrayList<>();

   List<PullRequestDelivery> opened() {
      return List.copyOf(opened);
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      opened.add(delivery);
      return new OpenedPullRequest(
            URI.create("https://github.com/" + delivery.base().repository().value() + "/pull/" + opened.size()),
            delivery.branch());
   }
}
