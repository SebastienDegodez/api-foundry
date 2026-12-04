package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Collectors;

/**
 * The calls of one operation of a consolidated document, in arrival order, and
 * what they give: each path parameter of its pattern, required, a string; each
 * query parameter observed, required when every call carried it, a string; its
 * request body, required when every call carried one; each response status, at
 * most {@value #STATUSES} in the order they came, « Observed in N calls », with
 * the media type of its first body. Headers are not consolidated.
 */
public record OperationCalls(TrafficOperation operation, List<ObservedCall> calls) {
   static final int STATUSES = 10;
   private static final String REQUEST = "request";
   private static final String RESPONSE = "response ";
   private static final String DESCRIPTION = "description";
   private static final String CONTENT = "content";
   private static final String REQUIRED = "required";
   private static final String SCHEMA = "schema";
   private static final String TYPE = "type";
   private static final String STRING = "string";
   private static final String OCTET_STREAM = "application/octet-stream";
   private static final String MEDIA_TYPE_CHARACTERS = "abcdefghijklmnopqrstuvwxyz0123456789!#$&^_.+-/";
   private static final int LONGEST_MEDIA_TYPE = 127;

   public OperationCalls {
      calls = List.copyOf(calls);
   }

   ConsolidatedOperation consolidated(HiddenParameters hidden, InferenceBudget budget) {
      List<InferredField> fields = new ArrayList<>();
      SequencedMap<String, DocumentNode> node = new LinkedHashMap<>();
      node.put(DESCRIPTION, observed(calls.size()));
      List<DocumentNode> parameters = new ArrayList<>(pathParameters());
      parameters.addAll(queryParameters(hidden, fields));
      Optional.of(parameters).filter(list -> !list.isEmpty())
            .ifPresent(list -> node.put("parameters", new DocumentSequence(list)));
      requestBody(budget, fields).ifPresent(body -> node.put("requestBody", body));
      node.put("responses", responses(budget, fields));
      return new ConsolidatedOperation(this, new OperationInference(new DocumentMapping(node), fields));
   }

   static DocumentMapping parameter(String name, String place, boolean required) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      entries.put("name", Documents.text(name));
      entries.put("in", Documents.text(place));
      entries.put(REQUIRED, new DocumentFlag(required));
      entries.put(SCHEMA, Documents.mapping(TYPE, Documents.text(STRING)));
      return new DocumentMapping(entries);
   }

   private List<DocumentNode> pathParameters() {
      return operation.pattern().namedSegments().stream()
            .map(segment -> (DocumentNode) parameter(segment.name().value(), "path", true)).toList();
   }

   private List<DocumentNode> queryParameters(HiddenParameters hidden, List<InferredField> fields) {
      QueryTally query = new QueryTally(hidden);
      calls.forEach(query::add);
      query.fields(calls.size(), fields);
      return query.parameters(calls.size());
   }

   private Optional<DocumentMapping> requestBody(InferenceBudget budget, List<InferredField> fields) {
      List<ObservedBody> bodies = calls.stream().flatMap(call -> call.request().input().body().stream()).toList();
      return Optional.of(bodies).filter(list -> !list.isEmpty()).map(list -> Documents.mapping(REQUIRED,
            new DocumentFlag(list.size() == calls.size()), CONTENT, content(REQUEST, list, budget, fields)));
   }

   private DocumentMapping responses(InferenceBudget budget, List<InferredField> fields) {
      SequencedMap<String, DocumentNode> responses = new LinkedHashMap<>();
      calls.stream().map(ObservedCall::response)
            .collect(Collectors.groupingBy(ObservedResponse::status, LinkedHashMap::new, Collectors.toList()))
            .entrySet().stream().limit(STATUSES).forEach(status -> responses.put(status.getKey(),
                  response(status.getKey(), status.getValue(), budget, fields)));
      return new DocumentMapping(responses);
   }

   private static DocumentMapping response(String status, List<ObservedResponse> responses, InferenceBudget budget,
         List<InferredField> fields) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      entries.put(DESCRIPTION, observed(responses.size()));
      List<ObservedBody> bodies = responses.stream().flatMap(response -> response.body().stream()).toList();
      Optional.of(bodies).filter(list -> !list.isEmpty())
            .ifPresent(list -> entries.put(CONTENT, content(RESPONSE + status, list, budget, fields)));
      return new DocumentMapping(entries);
   }

   /** The content of the bodies of one place, inferred, its fields listed. */
   private static DocumentMapping content(String place, List<ObservedBody> bodies, InferenceBudget budget,
         List<InferredField> fields) {
      SchemaTally root = SchemaInferenceV1.inferred(bodies, budget);
      root.unlisted(new SchemaPath(place, ""), fields);
      return Documents.mapping(mediaType(bodies.getFirst().mediaType()), Documents.mapping(SCHEMA, root.schema()));
   }

   /**
    * The media type as a document names it: without its parameters, in lower case;
    * {@code application/octet-stream} when it is not one.
    */
   private static String mediaType(MediaType observed) {
      String type = observed.value().split(";", 2)[0].strip().toLowerCase(Locale.ROOT);
      boolean valid = type.length() <= LONGEST_MEDIA_TYPE && type.indexOf('/') > 0
            && type.chars().allMatch(character -> MEDIA_TYPE_CHARACTERS.indexOf(character) >= 0);
      return valid ? type : OCTET_STREAM;
   }

   private static DocumentText observed(int calls) {
      return Documents.text("Observed in " + calls + (calls == 1 ? " call" : " calls"));
   }
}
