package io.github.qa.foundry.application.feature.githubrepositories;

import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import java.net.URI;
import java.util.ArrayList;
import java.util.List;

/**
 * In-memory delivery port of the acceptance tests: it records each pull request
 * it opens. A GitHub App without {@code contents:write} refuses before
 * recording anything, as the GitHub adapter checks the installation's
 * permissions before any write (proven against GitHub simulated by Microcks in
 * foundry-app).
 */
final class InMemoryPullRequestForge implements PullRequestForge {
   private final List<PullRequestDelivery> opened = new ArrayList<>();
   private boolean contentsWritable = true;

   void withoutContentsWrite() {
      contentsWritable = false;
   }

   List<PullRequestDelivery> opened() {
      return List.copyOf(opened);
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      if (!contentsWritable) {
         throw new ForgePermissionMissing("contents:write");
      }
      opened.add(delivery);
      return new OpenedPullRequest(
            URI.create("https://github.com/" + delivery.base().repository().value() + "/pull/" + opened.size()),
            delivery.snapshot().deliveryBranch());
   }
}
