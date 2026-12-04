package io.github.qa.foundry.application.design.query;

/**
 * Read model of {@link ProposeMicrocksTest} (E2.10): the API and operation to
 * test, the Microcks service and the address of Microcks' test launcher for it;
 * the contract is never changed. Foundry runs nothing (principle 7).
 */
public record MicrocksTestProposal(String apiName, String apiVersion, String operation, String service, String address,
      boolean contractChanged) {
}
