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
import org.junit.jupiter.api.Test;

/**
 * The response headers a real contract declares, by status, as the contract
 * reader gives them to the comparison with traffic (E2.9): a header its
 * response declares, in any case, is no divergence; one it does not declare, or
 * one another status declares, is.
 */
class DeclaredResponseHeadersTest {
   private static final String CONTRACT = """
         openapi: 3.0.3
         info:
           title: Order API
           version: "1.3"
         paths:
           /orders:
             post:
               responses:
                 "201":
                   description: created
                   headers:
                     X-Order-Version:
                       schema:
                         type: string
                 4XX:
                   description: refused
                   headers:
                     X-Refusal:
                       schema:
                         type: string
         """;

   @Test
   void aHeaderItsResponseDeclaresIsNoDivergenceWhateverItsCase() {
      List<String> diverging = headers(call("201"), List.of("x-order-version", "x-refusal", "x-request-id"));

      assertEquals(List.of("201 header x-refusal", "201 header x-request-id"), diverging);
   }

   @Test
   void aStatusTakesTheHeadersOfItsRange() {
      List<String> diverging = headers(call("409"), List.of("X-Refusal", "x-order-version"));

      assertEquals(List.of("409 header x-order-version"), diverging);
   }

   private static List<String> headers(ObservedCall call, List<String> names) {
      return new ComparedCalls(List.of(new ComparedCall(call, new CallTrail(Optional.empty(), names))))
            .compare(new SwaggerContractReader().read(new ContractDocument("order-api.yaml", CONTRACT)),
                  new PathDecisions(List.of()))
            .operations().stream().flatMap(operation -> operation.tally().divergences().stream())
            .map(divergence -> divergence.key().place().part() + " "
                  + divergence.key().place().field().location().identifier() + " "
                  + divergence.key().place().field().path())
            .toList();
   }

   private static ObservedCall call(String status) {
      return new ObservedCall(
            new ObservedRequest(new CallTarget("POST", "/orders"), new ObservedInput("", Optional.empty())),
            new ObservedResponse(status, Optional.empty()));
   }
}
