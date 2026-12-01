package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * One operation of a REST contract: its key, its parameters by name, its
 * optional request body and every response it declares, in contract order.
 */
public record ContractOperation(OperationKey operation, Map<String, SchemaSpec> parameters,
      Optional<SchemaSpec> requestBody, List<ResponseSpec> responses) {

   /**
    * The first declared success response (2xx), the one a nominal example takes.
    */
   public Optional<ResponseSpec> nominalResponse() {
      return responses.stream().filter(ResponseSpec::isSuccess).findFirst();
   }
}
