package io.github.qa.foundry.infrastructure.azuredevops;

import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;

/**
 * The two reads of Azure DevOps: a contract file on a branch (E1.1) and the
 * files of a branch (E5.6).
 */
record AzureDevOpsReads(RepositoryContracts contracts, RepositoryContractFiles files) {
}
