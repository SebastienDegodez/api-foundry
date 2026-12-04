package io.github.qa.foundry.app.workflows;

import io.github.qa.foundry.app.proposal.ProposalView;
import io.github.qa.foundry.application.design.command.ArazzoExamples;

/**
 * The examples given to the steps of an existing Arazzo as JSON (E3.8): what
 * each step was given and the proposal of the new examples under review, none
 * when every step reused an example of the contract or was flagged.
 */
public record ArazzoExamplesView(ArazzoExamples examples, ProposalView proposal) {
}
