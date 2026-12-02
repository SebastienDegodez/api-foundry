package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.api.CheckDeliveryHandler;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.PreviewDeliveryHandler;
import jakarta.inject.Singleton;

/**
 * The use cases of the way out of Foundry the proposal resource answers (E1.10,
 * E1.20): preview, checks and the edit of the pull request text.
 */
@Singleton
public record DeliveryHandlers(PreviewDeliveryHandler previewDelivery, CheckDeliveryHandler checkDelivery,
      EditPullRequestDescriptionHandler editPullRequestDescription) {
}
