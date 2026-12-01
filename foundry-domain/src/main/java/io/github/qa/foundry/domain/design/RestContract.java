package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The design's own model of a REST contract, built only by the contract reader
 * (E1.11).
 */
public record RestContract(String apiName, String apiVersion, List<ContractOperation> operations,
      List<UnresolvedReference> unresolvedReferences) {
}
