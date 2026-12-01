package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.OperationKey;

/** Published record: an item submitted for a human decision. */
public record ReviewItemDraft(OperationKey operation, String itemName, String technique) {
}
