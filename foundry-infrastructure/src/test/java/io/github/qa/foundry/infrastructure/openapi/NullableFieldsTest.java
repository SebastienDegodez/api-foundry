package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.design.CallTarget;
import io.github.qa.foundry.domain.design.CallTrail;
import io.github.qa.foundry.domain.design.ComparedCall;
import io.github.qa.foundry.domain.design.ComparedCalls;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.ObservedBody;
import io.github.qa.foundry.domain.design.ObservedCall;
import io.github.qa.foundry.domain.design.ObservedInput;
import io.github.qa.foundry.domain.design.ObservedRequest;
import io.github.qa.foundry.domain.design.ObservedResponse;
import io.github.qa.foundry.domain.design.PathDecisions;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * A field the contract declares nullable, {@code nullable: true} in OpenAPI 3.0
 * or {@code type: [string, "null"]} in 3.1, may arrive {@code null} without
 * diverging; a field that is not, diverges (E2.9, E2.16).
 */
class NullableFieldsTest {
   @ParameterizedTest(name = "OpenAPI {0}, status {1}: {3}")
   @CsvSource(delimiter = '|', value = {"3.0.3|'{type: string, nullable: true}'|null|''",
         "3.1.0|'{type: [string, \"null\"]}'|null|''", "3.1.0|'{type: [string, \"null\"]}'|7|200 status",
         "3.0.3|'{type: string}'|null|200 status"})
   void aNullableFieldMayArriveNull(String version, String schema, String status, String diverging) {
      String contract = """
            openapi: %s
            info:
              title: Order API
              version: "1.3"
            paths:
              /orders:
                get:
                  responses:
                    "200":
                      description: found
                      content:
                        application/json:
                          schema:
                            type: object
                            properties:
                              status: %s
            """.formatted(version, schema);

      assertEquals(diverging.isEmpty() ? List.of() : List.of(diverging), divergences(contract, status));
   }

   private static List<String> divergences(String contract, String status) {
      ObservedCall call = new ObservedCall(
            new ObservedRequest(new CallTarget("GET", "/orders"), new ObservedInput("", Optional.empty())),
            new ObservedResponse("200",
                  Optional.of(new ObservedBody("{\"status\":" + status + "}", new MediaType("application/json")))));
      return new ComparedCalls(List.of(new ComparedCall(call, new CallTrail(Optional.empty(), List.of()))))
            .compare(new SwaggerContractReader().read(new ContractDocument("order-api.yaml", contract)),
                  new PathDecisions(List.of()))
            .operations().stream().flatMap(operation -> operation.tally().divergences().stream())
            .map(divergence -> divergence.key().place().part() + " " + divergence.key().place().field().path())
            .toList();
   }
}
