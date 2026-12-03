package io.github.qa.foundry.infrastructure.otlp;

import com.google.protobuf.CodedInputStream;
import com.google.protobuf.ExtensionRegistryLite;
import com.google.protobuf.WireFormat;
import java.io.IOException;
import java.io.InputStream;
import io.github.qa.foundry.application.traffic.port.TraceReader;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.application.traffic.port.TracesTooLarge;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
import io.github.qa.foundry.domain.traffic.SpanKind;
import io.opentelemetry.proto.common.v1.AnyValue;
import io.opentelemetry.proto.common.v1.KeyValue;
import java.util.ArrayList;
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
 * {@value #NESTING_LIMIT} levels, with {@link TracesNotReadable}; one holding
 * more than {@value #SPANS_LIMIT} spans or {@value #ATTRIBUTES_LIMIT}
 * attributes with {@link TracesTooLarge} (§11 Innocuité). Reads the stream as
 * it comes, one attribute at a time, never holding the whole export nor a whole
 * span as protocol objects: what it keeps is what it answers, about 45 bytes a
 * span and 115 an attribute beyond their text, at most some 12 MiB for an
 * export of tiny attributes. The caller bounds the stream.
 */
public final class OtlpProtobufTraces implements TraceReader {
   static final int NESTING_LIMIT = 32;
   static final int SPANS_LIMIT = 20_000;
   static final int ATTRIBUTES_LIMIT = 100_000;
   private static final String JOINED = ", ";
   private static final int RESOURCE_SPANS = tag(1, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int SCOPE_SPANS = tag(2, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int SPAN = tag(2, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int KIND = tag(6, WireFormat.WIRETYPE_VARINT);
   private static final int ATTRIBUTE = tag(9, WireFormat.WIRETYPE_LENGTH_DELIMITED);

   @Override
   public List<Span> spans(InputStream payload) {
      try {
         CodedInputStream input = CodedInputStream.newInstance(payload);
         input.setRecursionLimit(NESTING_LIMIT);
         Read read = new Read(input);
         read.fields(RESOURCE_SPANS, () -> read.fields(SCOPE_SPANS, () -> read.fields(SPAN, read::span)));
         return read.spans();
      } catch (IOException notAnExport) {
         throw new TracesNotReadable(notAnExport);
      }
   }

   /** Reads one nested message, its limit pushed on the stream. */
   private interface Fields {
      void read() throws IOException;
   }

   /**
    * The export being read: the stream, and the spans and attributes read so far.
    */
   private static final class Read {
      private final CodedInputStream input;
      private final List<Span> spans = new ArrayList<>();
      private int attributes;

      Read(CodedInputStream input) {
         this.input = input;
      }

      List<Span> spans() {
         return spans;
      }

      void fields(int tag, Fields nested) throws IOException {
         for (int read = input.readTag(); read != 0; read = input.readTag()) {
            if (read == tag) {
               int outer = input.pushLimit(input.readRawVarint32());
               nested.read();
               input.popLimit(outer);
               continue;
            }
            input.skipField(read);
         }
      }

      void span() throws IOException {
         if (spans.size() == SPANS_LIMIT) {
            throw new TracesTooLarge("spans", SPANS_LIMIT);
         }
         int kind = 0;
         Map<String, String> texts = new LinkedHashMap<>();
         for (int read = input.readTag(); read != 0; read = input.readTag()) {
            if (read == KIND) {
               kind = input.readEnum();
               continue;
            }
            if (read == ATTRIBUTE) {
               attribute(input.readMessage(KeyValue.parser(), ExtensionRegistryLite.getEmptyRegistry()), texts);
               continue;
            }
            input.skipField(read);
         }
         spans.add(new Span(kind(kind), new SpanAttributes(texts)));
      }

      private void attribute(KeyValue attribute, Map<String, String> texts) {
         attributes++;
         if (attributes > ATTRIBUTES_LIMIT) {
            throw new TracesTooLarge("attributes", ATTRIBUTES_LIMIT);
         }
         text(attribute.getValue()).ifPresent(text -> texts.putIfAbsent(attribute.getKey(), text));
      }
   }

   /** The tag of a field on the wire: its number and its wire type. */
   private static int tag(int field, int wireType) {
      return field << 3 | wireType;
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
