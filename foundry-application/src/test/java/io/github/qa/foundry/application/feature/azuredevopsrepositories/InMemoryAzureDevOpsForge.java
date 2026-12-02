package io.github.qa.foundry.application.feature.azuredevopsrepositories;

import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import java.net.URI;
import java.util.ArrayList;
import java.util.List;

/**
 * In-memory delivery port of the Azure DevOps acceptance tests: it records each
 * branch it pushes with its pull request. A token without « Code (Read &amp;
 * Write) » refuses before recording anything, as the Azure DevOps adapter has
 * the identity's rights evaluated before any push (proven against Azure DevOps
 * simulated by Microcks in foundry-app).
 */
final class InMemoryAzureDevOpsForge implements PullRequestForge {
   private final List<PullRequestDelivery> pushed = new ArrayList<>();
   private boolean codeWritable = true;

   void withoutCodeWrite() {
      codeWritable = false;
   }

   List<PullRequestDelivery> pushed() {
      return List.copyOf(pushed);
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      if (!codeWritable) {
         throw new ForgePermissionMissing("Code (Read & Write)");
      }
      pushed.add(delivery);
      return new OpenedPullRequest(
            URI.create("https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/" + pushed.size()),
            delivery.branch());
   }
}
