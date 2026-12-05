package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * {@code traffic.dedup v1} on a response that requires its {@code status}
 * (E2.16): a body that lacks it, or a body of another root type than the object
 * declared, is outside the contract and its candidate says so; a call without
 * response body is incomplete, never missing a field.
 */
class RequiredFieldsDeduplicationTest {
   private static final MediaType JSON = new MediaType("application/json");

   @ParameterizedTest(name = "{0}: noted «{1}»")
   @CsvSource(delimiter = '|', value = {"'{\"status\":\"PAID\",\"total\":3}'|''",
         "'{\"total\":3}'|response.body.status", "'[{\"status\":\"PAID\"}]'|response.body.status",
         "'{\"status\":\"PAID\"}'|''", "''|''"})
   void aBodyThatLacksARequiredFieldIsOutsideTheContract(String body, String noted) {
      ObservedCall call = new ObservedCall(
            new ObservedRequest(new CallTarget("GET", "/orders/1"), new ObservedInput("", Optional.empty())),
            new ObservedResponse("200", body.isEmpty() ? Optional.empty() : Optional.of(new ObservedBody(body, JSON))));

      Example candidate = new ObservedCalls(List.of(call)).casesFor(contract()).stream().findFirst().orElseThrow()
            .candidate();

      assertEquals(noted,
            String.join(", ",
                  candidate.values().notes().stream().filter(note -> ValueNote.OUTSIDE_CONTRACT.equals(note.reason()))
                        .map(note -> note.path().text()).toList()));
   }

   private static RestContract contract() {
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      properties.put("status", scalar("string"));
      properties.put("total", scalar("number"));
      SchemaSpec order = new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(properties, List.of("status")), Optional.empty())));
      ContractOperation read = new ContractOperation(new OperationKey("GET /orders/{id}"),
            new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.empty()),
                  new ResponseSpecs(List.of(new ResponseSpec("200", Optional
                        .of(new DeclaredContent(JSON, new BodySpec(Optional.of(order), DeclaredExamples.none()))))))));
      return new RestContract(ApiIdentity.of("Order API", "1.3"),
            new ContractPaths(new ContractOperations(List.of(read)), new UnresolvedReferences(List.of())));
   }

   private static SchemaSpec scalar(String type) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of(type), SchemaMembers.none()));
   }
}
