package io.github.qa.foundry.infrastructure.otlp;

import com.google.protobuf.CodedInputStream;
import java.io.IOException;
import java.io.InputStream;
import io.github.qa.foundry.application.traffic.port.TraceReader;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
import io.github.qa.foundry.domain.traffic.SpanKind;
import io.opentelemetry.proto.collector.trace.v1.ExportTraceServiceRequest;
import io.opentelemetry.proto.common.v1.AnyValue;
import io.opentelemetry.proto.common.v1.KeyValue;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

/**
 * Reads an OTLP trace export in its protobuf encoding,
 * {@code ExportTraceServiceRequest} of the OpenTelemetry protocol, whose
 * classes are generated from its {@code .proto} files (E2.1). Anti-Corruption
 * Layer: each span leaves as its kind and its attributes written as text; an
 * array of scalars is joined with {@code ", "} (the HTTP header attributes),
 * any other nested value and the protocol's own identifiers are left out.
 * Refuses a payload that is not such an export, or nests deeper than
 * {@value #NESTING_LIMIT} levels, with {@link TracesNotReadable}. Reads the
 * stream as it comes, without holding the whole export as bytes: the caller
 * bounds the stream.
 */
public final class OtlpProtobufTraces implements TraceReader {
   static final int NESTING_LIMIT = 32;
   private static final String JOINED = ", ";

   @Override
   public List<Span> spans(InputStream payload) {
      return request(payload).getResourceSpansList().stream().flatMap(resource -> resource.getScopeSpansList().stream())
            .flatMap(scope -> scope.getSpansList().stream()).map(OtlpProtobufTraces::span).toList();
   }

   private static ExportTraceServiceRequest request(InputStream payload) {
      try {
         CodedInputStream input = CodedInputStream.newInstance(payload);
         input.setRecursionLimit(NESTING_LIMIT);
         ExportTraceServiceRequest request = ExportTraceServiceRequest.parseFrom(input);
         input.checkLastTagWas(0);
         return request;
      } catch (IOException notAnExport) {
         throw new TracesNotReadable(notAnExport);
      }
   }

   private static Span span(io.opentelemetry.proto.trace.v1.Span span) {
      return new Span(kind(span.getKindValue()), new SpanAttributes(attributes(span.getAttributesList())));
   }

   private static SpanKind kind(int kind) {
      return switch (kind) {
         case 1 -> SpanKind.INTERNAL;
         case 2 -> SpanKind.SERVER;
         case 3 -> SpanKind.CLIENT;
         case 4 -> SpanKind.PRODUCER;
         case 5 -> SpanKind.CONSUMER;
         default -> SpanKind.UNSPECIFIED;
      };
   }

   private static Map<String, String> attributes(List<KeyValue> attributes) {
      Map<String, String> texts = new LinkedHashMap<>();
      attributes.forEach(
            attribute -> text(attribute.getValue()).ifPresent(text -> texts.putIfAbsent(attribute.getKey(), text)));
      return texts;
   }

   private static Optional<String> text(AnyValue value) {
      return switch (value.getValueCase()) {
         case STRING_VALUE -> Optional.of(value.getStringValue());
         case INT_VALUE -> Optional.of(String.valueOf(value.getIntValue()));
         case BOOL_VALUE -> Optional.of(String.valueOf(value.getBoolValue()));
         case DOUBLE_VALUE -> Optional.of(String.valueOf(value.getDoubleValue()));
         case ARRAY_VALUE -> Optional.of(value.getArrayValue().getValuesList().stream()
               .filter(element -> element.getValueCase() != AnyValue.ValueCase.ARRAY_VALUE)
               .flatMap(element -> text(element).stream()).collect(Collectors.joining(JOINED)));
         default -> Optional.empty();
      };
   }
}
