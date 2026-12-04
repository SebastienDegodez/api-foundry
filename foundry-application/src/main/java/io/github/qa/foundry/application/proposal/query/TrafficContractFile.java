package io.github.qa.foundry.application.proposal.query;

/** Read Model: the file of a consolidated OpenAPI, its name and YAML text. */
public record TrafficContractFile(String name, String content) {
}
