package io.github.qa.foundry.infrastructure.azuredevops;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.Optional;

/**
 * A repository as Azure DevOps addresses it: its organization (the collection
 * on Azure DevOps Server), its project and its name, from a repository of the
 * forge {@code azure-devops} ({@code contoso/Payments/order-api}).
 */
record AzureDevOpsRepository(String organization, String project, String name) {
   /** This repository, when it lives on Azure DevOps; none on another forge. */
   static Optional<AzureDevOpsRepository> of(RepositoryName repository) {
      return Optional.of(repository).filter(onAzure -> onAzure.forge() == Forge.AZURE_DEVOPS)
            .map(onAzure -> onAzure.value().split("/"))
            .map(segments -> new AzureDevOpsRepository(segments[0], segments[1], segments[2]));
   }

   /** {@code /{organization}/{project}/_apis/git/repositories/{repository}}. */
   String path(String repository) {
      return "/" + organization + "/" + project + "/_apis/git/repositories/" + repository;
   }

   /** {@code /{organization}/{project}/_apis/git/repositories/{name}}. */
   String path() {
      return path(name);
   }

   /** {@code organization/project/repository}, as a person names it. */
   String named() {
      return organization + "/" + project + "/" + name;
   }

   /** {@code /{organization}/{project}/_apis/policy/evaluations}. */
   String policyEvaluations() {
      return "/" + organization + "/" + project + "/_apis/policy/evaluations";
   }

   /** {@code /{organization}/_apis/security/permissionevaluationbatch}. */
   String permissionEvaluation() {
      return "/" + organization + "/_apis/security/permissionevaluationbatch";
   }
}
