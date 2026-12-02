package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * Story #83: an operation whose request offers a stream ({@code stream}, a
 * boolean) that no response describes ({@code text/event-stream}) is reported
 * {@code StreamingNotDescribed} and gets no example asking for the stream
 * (E1.4, AC-03).
 */
class StreamingNotDescribedTest {
   private static final OperationKey CHAT = new OperationKey("POST /chat/completions");
   private static final OperationKey MODELS = new OperationKey("GET /models");
   private static final MediaType JSON = new MediaType("application/json");
   private static final MediaType EVENT_STREAM = new MediaType("text/event-stream");

   @Test
   void reportsAnOperationOfferingAStreamItDoesNotDescribeAndKeepsItsOtherExamples() {
      ExampleDesign design = design(
            operation(CHAT, request(streamOf("boolean"), "{\"messages\":[]}"), json("200"), json("429")));

      assertEquals(List.of(new DesignNotice(CHAT, DesignNoticeReason.STREAMING_NOT_DESCRIBED)), design.notices());
      assertEquals("StreamingNotDescribed", DesignNoticeReason.STREAMING_NOT_DESCRIBED.text());
      assertEquals(List.of("nominal", "declared-error-429"), names(design, CHAT));
   }

   @Test
   void designsNoExampleWhoseRequestAsksForTheStreamTheContractDoesNotDescribe() {
      ExampleDesign design = design(
            operation(CHAT, request(streamOf("boolean"), "{ \"messages\": [], \"stream\" : true }"), json("200"),
                  json("429")),
            operation(MODELS, new RequestSpec(ParameterSpecs.none(), Optional.empty()), json("200"), json("429")));

      assertEquals(List.of(), names(design, CHAT));
      assertEquals(List.of("nominal", "declared-error-429"), names(design, MODELS));
      assertEquals(List.of(new DesignNotice(CHAT, DesignNoticeReason.STREAMING_NOT_DESCRIBED)), design.notices());
   }

   @Test
   void keepsARequestThatDoesNotAskForTheStream() {
      ExampleDesign design = design(
            operation(CHAT, request(streamOf("boolean"), "{\"stream\":false}"), json("200"), json("429")));

      assertEquals(List.of("nominal", "declared-error-429"), names(design, CHAT));
   }

   @Test
   void reportsTheMissingErrorResponseBeforeTheUndescribedStream() {
      ExampleDesign design = design(operation(CHAT, request(streamOf("boolean"), "{}"), json("200")));

      assertEquals(List.of(new DesignNotice(CHAT, DesignNoticeReason.NO_DECLARED_ERROR_RESPONSE),
            new DesignNotice(CHAT, DesignNoticeReason.STREAMING_NOT_DESCRIBED)), design.notices());
   }

   static Stream<Arguments> noUndescribedStream() {
      ResponseSpec describedStream = new ResponseSpec("200", content(JSON), List.of(JSON, EVENT_STREAM));
      return Stream.of(
            Arguments.of("the stream is described", request(streamOf("boolean"), "{\"stream\":true}"), describedStream),
            Arguments.of("stream is not a boolean", request(streamOf("string"), "{\"stream\":true}"), json("200")),
            Arguments.of("no stream property", request(new LinkedHashMap<>(), "{\"stream\":true}"), json("200")),
            Arguments.of("no request body", new RequestSpec(ParameterSpecs.none(), Optional.empty()), json("200")));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("noUndescribedStream")
   void neitherReportsNorLeavesOutWhenNoStreamIsOfferedWithoutDescription(String reason, RequestSpec request,
         ResponseSpec success) {
      ExampleDesign design = design(operation(CHAT, request, success, json("429")));

      assertEquals(List.of(), design.notices());
      assertEquals(List.of("nominal", "declared-error-429"), names(design, CHAT));
   }

   @Test
   void aResponseBuiltFromItsContentDeclaresThatContentsMediaTypeOnly() {
      assertEquals(List.of(JSON), new ResponseSpec("200", content(JSON)).mediaTypes());
      assertEquals(List.of(), new ResponseSpec("204", Optional.empty()).mediaTypes());
   }

   private static ExampleDesign design(ContractOperation... operations) {
      return ExampleDesigner.standard().design(
            new RestContract(ApiIdentity.of("OpenAI-compatible API", "1.0.0"),
                  new ContractPaths(new ContractOperations(List.of(operations)), new UnresolvedReferences(List.of()))),
            ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE, ValueLanguage.FR, new SeededDrawSource()));
   }

   private static List<String> names(ExampleDesign design, OperationKey operation) {
      return design.examples().stream().filter(example -> example.operation().equals(operation)).map(Example::name)
            .toList();
   }

   private static ContractOperation operation(OperationKey key, RequestSpec request, ResponseSpec... responses) {
      return new ContractOperation(key, new OperationSpec(request, new ResponseSpecs(List.of(responses))));
   }

   private static SequencedMap<String, SchemaSpec> streamOf(String type) {
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      properties.put("messages", schema("array", SchemaMembers.none()));
      properties.put("stream", schema(type, SchemaMembers.none()));
      return properties;
   }

   private static RequestSpec request(SequencedMap<String, SchemaSpec> properties, String example) {
      return new RequestSpec(ParameterSpecs.none(),
            Optional.of(
                  new SchemaSpec(new DeclaredValues(Optional.of(new ExampleValue(example)), EnumeratedValues.none()),
                        new SchemaStructure(SchemaType.of("object"),
                              new SchemaMembers(new Properties(properties, List.of()), Optional.empty())))));
   }

   private static SchemaSpec schema(String type, SchemaMembers members) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of(type), members));
   }

   private static ResponseSpec json(String status) {
      return new ResponseSpec(status, content(JSON));
   }

   private static Optional<DeclaredContent> content(MediaType mediaType) {
      SequencedMap<String, ExampleValue> examples = new LinkedHashMap<>();
      examples.put("example", new ExampleValue("{}"));
      return Optional
            .of(new DeclaredContent(mediaType, new BodySpec(Optional.empty(), new DeclaredExamples(examples))));
   }
}
