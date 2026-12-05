package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.design.CallTarget;
import io.github.qa.foundry.domain.design.CallTrail;
import io.github.qa.foundry.domain.design.ComparedCall;
import io.github.qa.foundry.domain.design.ComparedCalls;
import io.github.qa.foundry.domain.design.ContractDocument;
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
 * The parameters an example gives values to, as Microcks reads them (E1.1): the
 * path and query ones, by name; a header or a cookie of the same name never
 * takes a path parameter's place, nor does a query parameter, and an
 * operation's parameter replaces its path item's.
 */
class ParameterPlacesTest {
   private static final String CONTRACT = """
         openapi: 3.0.3
         info:
           title: Order API
           version: "1.3"
         paths:
           /orders/{id}:
             parameters:
               - {name: id, in: path, required: true, schema: {type: string}}
               - {name: size, in: query, schema: {type: string}}
             get:
               parameters:
                 - {name: id, in: header, schema: {type: integer}}
                 - {name: id, in: query, schema: {type: boolean}}
                 - {name: session, in: cookie, schema: {type: string}}
                 - {name: size, in: query, schema: {type: integer}}
               responses:
                 "200":
                   description: found
         """;

   @ParameterizedTest(name = "{0}?{1}: {2}")
   @CsvSource(delimiter = '|', value = {"/orders/abc|size=7|''", "/orders/abc|size=big|query size"})
   void onlyPathAndQueryParametersAreExampleParametersAPathOneFirst(String path, String query, String diverging) {
      ObservedCall call = new ObservedCall(
            new ObservedRequest(new CallTarget("GET", path), new ObservedInput(query, Optional.empty())),
            new ObservedResponse("200", Optional.empty()));

      List<String> divergences = new ComparedCalls(
            List.of(new ComparedCall(call, new CallTrail(Optional.empty(), List.of()))))
            .compare(new SwaggerContractReader().read(new ContractDocument("order-api.yaml", CONTRACT)),
                  new PathDecisions(List.of()))
            .operations().stream().flatMap(operation -> operation.tally().divergences().stream())
            .map(divergence -> divergence.key().place().field().location().identifier() + " "
                  + divergence.key().place().field().path())
            .toList();

      assertEquals(diverging.isEmpty() ? List.of() : List.of(diverging), divergences);
   }
}
