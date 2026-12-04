package io.github.qa.foundry.infrastructure.otlp;

import com.fasterxml.jackson.core.JsonFactory;
import com.fasterxml.jackson.core.JsonParser;
import com.fasterxml.jackson.core.JsonToken;
import com.fasterxml.jackson.core.StreamReadConstraints;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.application.traffic.port.TracesTooLarge;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanKind;
import java.io.IOException;
import java.io.InputStream;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.StringJoiner;

/**
 * Reads an OTLP trace export in the JSON encoding of OTLP/HTTP (E2.1), as a
 * Collector's {@code otlphttp} exporter with {@code encoding: json} sends it:
 * the fields of {@code ExportTraceServiceRequest} in lowerCamelCase, a span
 * kind as its number (or, leniently, its name), an {@code intValue} as a
 * decimal string or a number, the identifiers in hexadecimal, left out but the
 * span's {@code traceId} (E2.9). Anti-Corruption Layer: gives the very spans
 * {@link OtlpProtobufTraces} gives of the same export in protobuf, each as its
 * kind and its attributes written as text, an array of scalars joined with
 * {@code ", "}, any other nested value left out, the {@code service.name} of a
 * resource given to each of its spans that does not carry its own (E2.4), the
 * span's {@code traceId} kept as the attribute {@code trace_id}, a sender's own
 * attribute of that name dropped (E2.9); a {@code traceId} that is not text is
 * left out. Walks the stream token by token with Jackson's streaming parser,
 * never holding the export as a tree, an unknown field skipped unread, nesting
 * at most {@value #MOST_NESTING} deep; its spans and attributes are bounded by
 * the bytes read as the protobuf walker bounds them (§11 Innocuité), beyond,
 * {@link TracesTooLarge}. Refuses a payload that is not such an export with
 * {@link TracesNotReadable}. The caller bounds the stream.
 */
public final class OtlpJsonTraces {
   static final int MOST_NESTING = 32;
   private static final JsonFactory JSON = JsonFactory.builder().streamReadConstraints(
         StreamReadConstraints.builder().maxNestingDepth(MOST_NESTING).maxNumberLength(400).build()).build();
   private static final String JOINED = ", ";
   private static final List<String> KINDS = List.of("SPAN_KIND_UNSPECIFIED", "SPAN_KIND_INTERNAL", "SPAN_KIND_SERVER",
         "SPAN_KIND_CLIENT", "SPAN_KIND_PRODUCER", "SPAN_KIND_CONSUMER");

   /** The spans of the JSON export this stream holds, read as it comes. */
   public List<Span> spans(InputStream payload) {
      try (JsonParser parser = JSON.createParser(payload)) {
         Read read = new Read(parser);
         parser.nextToken();
         read.fields(field -> read.elementsIf(field, "resourceSpans", read::resourceSpans));
         return read.spans();
      } catch (IOException notAnExport) {
         throw new TracesNotReadable(notAnExport);
      }
   }

   /** Reads the value of one field, the parser on its first token. */
   private interface Field {
      boolean read(String name) throws IOException;
   }

   /** Reads one element of an array, the parser on its first token. */
   private interface Element {
      void read() throws IOException;
   }

   /** The export being read: the parser, and the spans and attributes so far. */
   private static final class Read {
      private final JsonParser parser;
      private final List<KeptSpan> spans = new ArrayList<>();
      private long attributes;

      Read(JsonParser parser) {
         this.parser = parser;
      }

      List<Span> spans() {
         return spans.stream().map(KeptSpan::span).toList();
      }

      /**
       * The spans of one resource, given its {@code service.name} whatever the order
       * of its fields.
       */
      void resourceSpans() throws IOException {
         int first = spans.size();
         Map<String, String> resource = new LinkedHashMap<>();
         fields(field -> {
            if ("resource".equals(field)) {
               fields(attributes -> elementsIf(attributes, "attributes", () -> attribute(resource)));
               return true;
            }
            return elementsIf(field, "scopeSpans", () -> fields(scope -> elementsIf(scope, "spans", this::span)));
         });
         KeptSpan.serve(spans.subList(first, spans.size()), resource);
      }

      /**
       * Reads the fields of the object the parser is on, each by the field reader,
       * skipping those it does not read; a {@code null} reads as an empty object.
       */
      void fields(Field field) throws IOException {
         if (parser.currentToken() == JsonToken.VALUE_NULL) {
            return;
         }
         expect(JsonToken.START_OBJECT);
         for (String name = parser.nextFieldName(); name != null; name = parser.nextFieldName()) {
            parser.nextToken();
            if (parser.currentToken() == JsonToken.VALUE_NULL || !field.read(name)) {
               parser.skipChildren();
            }
         }
         expect(JsonToken.END_OBJECT);
      }

      /** Reads the elements of the array of that field, when it is the one named. */
      boolean elementsIf(String field, String named, Element element) throws IOException {
         if (!named.equals(field)) {
            return false;
         }
         expect(JsonToken.START_ARRAY);
         for (JsonToken token = parser.nextToken(); token != JsonToken.END_ARRAY; token = parser.nextToken()) {
            element.read();
         }
         return true;
      }

      void span() throws IOException {
         if (spans.size() >= OtlpProtobufTraces.LEAST + bytesRead() / OtlpProtobufTraces.BYTES_PER_SPAN) {
            throw new TracesTooLarge("spans");
         }
         SpanKind[] kind = {SpanKind.UNSPECIFIED};
         List<Optional<String>> trace = new ArrayList<>(List.of(Optional.empty()));
         Map<String, String> texts = new LinkedHashMap<>();
         fields(field -> {
            if ("kind".equals(field)) {
               kind[0] = kind();
               return true;
            }
            if ("traceId".equals(field) && parser.currentToken() == JsonToken.VALUE_STRING) {
               trace.set(0, Optional.of(parser.getText()));
               return true;
            }
            return elementsIf(field, "attributes", () -> attribute(texts));
         });
         spans.add(new KeptSpan(kind[0], KeptSpan.traced(texts, trace.get(0))));
      }

      private SpanKind kind() throws IOException {
         if (parser.currentToken() == JsonToken.VALUE_STRING) {
            return OtlpProtobufTraces.kind(KINDS.indexOf(parser.getText()));
         }
         expect(JsonToken.VALUE_NUMBER_INT);
         return OtlpProtobufTraces.kind(parser.getIntValue());
      }

      private void attribute(Map<String, String> texts) throws IOException {
         counted();
         String[] key = {""};
         List<Optional<String>> text = new ArrayList<>(List.of(Optional.empty()));
         fields(field -> {
            if ("key".equals(field)) {
               expect(JsonToken.VALUE_STRING);
               key[0] = parser.getText();
               return true;
            }
            if ("value".equals(field)) {
               text.set(0, value(true));
               return true;
            }
            return false;
         });
         text.get(0).ifPresent(value -> texts.putIfAbsent(key[0], value));
      }

      /**
       * The text of an {@code AnyValue}; an array's only at the attribute's level.
       */
      private Optional<String> value(boolean arrays) throws IOException {
         List<Optional<String>> text = new ArrayList<>(List.of(Optional.empty()));
         fields(field -> {
            if ("arrayValue".equals(field) && arrays) {
               text.set(0, Optional.of(array()));
               return true;
            }
            Optional<String> scalar = scalar(field);
            scalar.ifPresent(found -> text.set(0, scalar));
            return scalar.isPresent();
         });
         return text.get(0);
      }

      private Optional<String> scalar(String field) throws IOException {
         return switch (field) {
            case "stringValue" -> Optional.of(text(JsonToken.VALUE_STRING));
            case "boolValue" -> Optional.of(String.valueOf(bool()));
            case "intValue" -> Optional.of(String.valueOf(integer()));
            case "doubleValue" -> Optional.of(String.valueOf(decimal()));
            default -> Optional.empty();
         };
      }

      /** The scalar elements of an array joined, each element counted. */
      private String array() throws IOException {
         StringJoiner joined = new StringJoiner(JOINED);
         fields(field -> elementsIf(field, "values", () -> {
            counted();
            value(false).ifPresent(joined::add);
         }));
         return joined.toString();
      }

      private String text(JsonToken expected) throws IOException {
         expect(expected);
         return parser.getText();
      }

      private boolean bool() throws IOException {
         if (!parser.currentToken().isBoolean()) {
            throw new IOException("Not a boolean in an OTLP export");
         }
         return parser.getBooleanValue();
      }

      /** An int64, written as a decimal string or as a number. */
      private long integer() throws IOException {
         if (parser.currentToken() == JsonToken.VALUE_NUMBER_INT) {
            return parser.getLongValue();
         }
         try {
            return Long.parseLong(text(JsonToken.VALUE_STRING));
         } catch (NumberFormatException notAnInteger) {
            throw new IOException("Not an int64 in an OTLP export", notAnInteger);
         }
      }

      /**
       * A double, written as a number, or as a string ({@code "NaN"}, {@code "1.5"}).
       */
      private double decimal() throws IOException {
         if (parser.currentToken().isNumeric()) {
            return parser.getDoubleValue();
         }
         try {
            return Double.parseDouble(text(JsonToken.VALUE_STRING));
         } catch (NumberFormatException notADouble) {
            throw new IOException("Not a double in an OTLP export", notADouble);
         }
      }

      private void counted() {
         attributes++;
         if (attributes > OtlpProtobufTraces.LEAST + bytesRead() / OtlpProtobufTraces.BYTES_PER_ATTRIBUTE) {
            throw new TracesTooLarge("attributes");
         }
      }

      private long bytesRead() {
         return Math.max(0, parser.currentLocation().getByteOffset());
      }

      private void expect(JsonToken expected) throws IOException {
         if (parser.currentToken() != expected) {
            throw new IOException("Not an OTLP export: " + parser.currentToken() + " where " + expected);
         }
      }
   }
}
