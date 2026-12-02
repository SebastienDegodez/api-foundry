package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * Query: the contract of an API Microcks has imported, to inspect and generate
 * from like an uploaded file (E1.1).
 */
public record RetrieveImportedContract(ApiIdentity api) {
}
