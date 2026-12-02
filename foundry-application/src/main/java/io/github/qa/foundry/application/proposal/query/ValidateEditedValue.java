package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.ValueEdit;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: does the value a person is typing at a path of an item's example
 * conform to the schema of the contract (E5.5)? Asked at each keystroke of the
 * example editor; changes nothing.
 */
public record ValidateEditedValue(ProposalId proposalId, TeamSpaceId teamSpaceId, ReviewItemKey key, ValueEdit edit) {
}
