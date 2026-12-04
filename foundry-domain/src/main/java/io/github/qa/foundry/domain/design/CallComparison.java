package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * One call read against the operation it matched (E2.9), in this order: its
 * status, the names of its query, its path and query values, its request body,
 * then for a status the operation declares the names of its response headers
 * and its response body. Only what the call carries is judged (E2.10); a
 * header, query or path value never leaves the comparison, only its name.
 */
final class CallComparison {
   static final int MOST_NAMES = 64;

   private final OperationSpec specification;
   private final OperationMatch match;

   CallComparison(OperationSpec specification, OperationMatch match) {
      this.specification = specification;
      this.match = match;
   }

   /**
    * What the call shows, at most one finding of each divergence.
    */
   CallFindings compare(ObservedCall call, CallTrail trail) {
      CallFindings findings = new CallFindings();
      String status = call.status();
      Optional<ResponseSpec> answering = specification.responses().answering(status);
      if (answering.isEmpty()) {
         findings.found(DivergenceKey.named(status, DivergenceLocation.STATUS, "", DivergenceRule.STATUS_NOT_DECLARED),
               FindingDetail.none());
      }
      SequencedMap<String, ExampleValue> query = call.request().input().queryParameters();
      queryNames(List.copyOf(query.sequencedKeySet()), findings);
      parameterValues(query, findings);
      body(DivergencePlace.REQUEST, specification.request().body(), call.request().input().body(), findings);
      answering.ifPresent(response -> {
         findings.judge(status);
         headers(status, response, trail.headers(), findings);
         body(status, response.content().flatMap(content -> content.body().schema()), call.response().body(), findings);
      });
      return findings;
   }

   private void queryNames(List<String> names, CallFindings findings) {
      ParameterSpecs parameters = specification.request().parameters();
      findings.unnamed(Math.max(0, names.size() - MOST_NAMES));
      names.stream().limit(MOST_NAMES).filter(name -> listed(name, findings))
            .filter(name -> parameters.schema(name).isEmpty() && match.values().value(name).isEmpty())
            .forEach(name -> findings.found(DivergenceKey.named(DivergencePlace.REQUEST, DivergenceLocation.QUERY, name,
                  DivergenceRule.QUERY_PARAMETER_NOT_DECLARED), FindingDetail.none()));
   }

   /** Each path or query value outside its declared schema; its value withheld. */
   private void parameterValues(SequencedMap<String, ExampleValue> query, CallFindings findings) {
      ParameterSpecs parameters = specification.request().parameters();
      parameters.names().forEach(name -> {
         SchemaSpec schema = parameters.schema(name).orElseThrow();
         Optional<ExampleValue> path = match.values().value(name).map(ExampleValue::ofText);
         DivergenceLocation location = path.isPresent() ? DivergenceLocation.PATH : DivergenceLocation.QUERY;
         path.or(() -> Optional.ofNullable(query.get(name))).flatMap(value -> FieldPartition.outsideText(schema, value))
               .ifPresent(rule -> findings.found(DivergenceKey.named(DivergencePlace.REQUEST, location, name, rule),
                     FindingDetail.valued(new DeclaredField(false, schema), NamedValue.withheld())));
      });
   }

   private void headers(String status, ResponseSpec response, List<String> names, CallFindings findings) {
      findings.unnamed(Math.max(0, names.size() - MOST_NAMES));
      names.stream().limit(MOST_NAMES).filter(name -> !HttpHeaders.standard(name))
            .filter(name -> listed(name, findings))
            .filter(name -> !specification.responses().declaresHeader(response, name))
            .forEach(name -> findings.found(
                  DivergenceKey.named(status, DivergenceLocation.HEADER, name, DivergenceRule.HEADER_NOT_DECLARED),
                  FindingDetail.none()));
   }

   /**
    * A body walked along its declared object schema, when it is a JSON object: a
    * body of another media type reads as one JSON string ({@link ObservedBody}),
    * never judged. What the walk finds is kept only when the whole body is read; a
    * body Foundry does not read marks the call unread, and what the call shows
    * besides its body is kept.
    */
   private static void body(String part, Optional<SchemaSpec> schema, Optional<ObservedBody> observed,
         CallFindings findings) {
      Optional<SchemaSpec> declared = schema.filter(BodyComparison::declaresObject);
      if (declared.isEmpty() || observed.isEmpty()) {
         return;
      }
      CallFindings read = new CallFindings();
      try {
         ObservedObject.read(observed.orElseThrow().value()).ifPresent(
               object -> new BodyComparison(part, read).walk(FieldPath.root(), declared.orElseThrow(), object));
      } catch (UnreadableBody unreadable) {
         findings.unread();
         return;
      }
      findings.keep(read);
   }

   private static boolean listed(String name, CallFindings findings) {
      if (ObservedName.listable(name)) {
         return true;
      }
      findings.unnamed(1);
      return false;
   }
}
