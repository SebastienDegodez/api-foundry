package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/** Read model of a loaded contract. */
public record ContractOverview(String apiName, String apiVersion, List<OperationKey> operations) {
}
