package io.github.qa.foundry.application.feature.llmsimulation;

import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredContent;
import io.github.qa.foundry.domain.design.DeclaredExamples;
import io.github.qa.foundry.domain.design.DeclaredValues;
import io.github.qa.foundry.domain.design.EnumeratedValues;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.Properties;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.SchemaMembers;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.design.SchemaStructure;
import io.github.qa.foundry.domain.design.SchemaType;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Builds, step by step, the OpenAI-compatible contract a scenario of
 * llm-simulation.feature names, in business words: its operations, the
 * exchanges and error responses they declare, the stream a request offers. The
 * contract declares only what the steps say; every response is
 * {@code application/json}, none describes an event stream. The reference
 * contract of foundry-app ({@code openai.yaml}) is the full version, read by
 * the real swagger-parser reader in the integration tests.
 */
final class OpenAiCompatibleContract {
   private static final MediaType JSON = new MediaType("application/json");
   private static final Map<String, OperationKey> OPERATIONS = Map.of("la complétion de chat",
         new OperationKey("POST /chat/completions"), "les embeddings", new OperationKey("POST /embeddings"),
         "la liste des modèles", new OperationKey("GET /models"));

   private final String name;
   private final SequencedMap<OperationKey, Declared> operations = new LinkedHashMap<>();

   OpenAiCompatibleContract(String name) {
      this.name = name;
   }

   static OperationKey operation(String businessName) {
      OperationKey key = OPERATIONS.get(businessName);
      if (key == null) {
         throw new IllegalArgumentException("Opération inconnue des scénarios : " + businessName);
      }
      return key;
   }

   ContractDocument document() {
      return new ContractDocument(name + ".yaml", "contrat " + name);
   }

   /** Adds the operation with a success response and nothing else declared. */
   void declareOperation(String businessName) {
      operations.computeIfAbsent(operation(businessName), key -> new Declared(key.value().startsWith("POST")));
   }

   /** The request example and the success response example of the operation. */
   void declareExchange(String businessName, Optional<String> request, String response) {
      declareOperation(businessName);
      Declared declared = operations.get(operation(businessName));
      declared.request = request;
      declared.response = response;
   }

   void declareError(String businessName, String status, String body) {
      declareOperation(businessName);
      operations.get(operation(businessName)).errors.add(new ResponseSpec(status, content(body)));
   }

   /**
    * The request body offers {@code stream} (a boolean) and the request example
    * the contract declares is {@code request}.
    */
   void offerStream(String businessName, String request) {
      declareOperation(businessName);
      Declared declared = operations.get(operation(businessName));
      declared.offersStream = true;
      declared.request = Optional.of(request);
   }

   RestContract build() {
      int lastSpace = name.lastIndexOf(' ');
      List<ContractOperation> declared = operations.entrySet().stream()
            .map(operation -> new ContractOperation(operation.getKey(), operation.getValue().spec())).toList();
      return new RestContract(ApiIdentity.of(name.substring(0, lastSpace), name.substring(lastSpace + 1)),
            new ContractPaths(new ContractOperations(declared), new UnresolvedReferences(List.of())));
   }

   private static Optional<DeclaredContent> content(String body) {
      SequencedMap<String, ExampleValue> examples = new LinkedHashMap<>();
      examples.put("example", new ExampleValue(body));
      return Optional.of(new DeclaredContent(JSON,
            new BodySpec(
                  Optional.of(new SchemaSpec(DeclaredValues.none(),
                        new SchemaStructure(SchemaType.of("object"), SchemaMembers.none()))),
                  new DeclaredExamples(examples))));
   }

   /** What one operation declares, as the steps say it. */
   private static final class Declared {
      private final boolean hasBody;
      private Optional<String> request = Optional.empty();
      private String response = "{}";
      private boolean offersStream;
      private final List<ResponseSpec> errors = new ArrayList<>();

      private Declared(boolean hasBody) {
         this.hasBody = hasBody;
      }

      private OperationSpec spec() {
         List<ResponseSpec> responses = new ArrayList<>();
         responses.add(new ResponseSpec("200", content(response)));
         responses.addAll(errors);
         return new OperationSpec(new RequestSpec(new ParameterSpecs(new LinkedHashMap<>()), body()),
               new ResponseSpecs(responses));
      }

      private Optional<SchemaSpec> body() {
         if (!hasBody) {
            return Optional.empty();
         }
         SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
         if (offersStream) {
            properties.put("stream", new SchemaSpec(DeclaredValues.none(),
                  new SchemaStructure(SchemaType.of("boolean"), SchemaMembers.none())));
         }
         return Optional.of(new SchemaSpec(new DeclaredValues(request.map(ExampleValue::new), EnumeratedValues.none()),
               new SchemaStructure(SchemaType.of("object"),
                     new SchemaMembers(new Properties(properties, List.of()), Optional.empty()))));
      }
   }
}
