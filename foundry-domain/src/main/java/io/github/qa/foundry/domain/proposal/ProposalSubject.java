package io.github.qa.foundry.domain.proposal;

/** What a proposal is about: API name, API version and file-name stem. */
public record ProposalSubject(String apiName, String apiVersion, String fileStem) {
}
