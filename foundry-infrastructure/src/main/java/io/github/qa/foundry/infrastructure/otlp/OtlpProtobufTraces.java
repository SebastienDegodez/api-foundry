package io.github.qa.foundry.infrastructure.otlp;

import com.google.protobuf.CodedInputStream;
import com.google.protobuf.WireFormat;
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
import java.util.HexFormat;
import java.util.Optional;
import java.util.StringJoiner;

/**
 * Reads an OTLP trace export in its protobuf encoding,
 * {@code ExportTraceServiceRequest} of the OpenTelemetry protocol (E2.1), whose
 * field numbers are those of its {@code .proto} files. Anti-Corruption Layer:
 * each span leaves as its kind and its attributes written as text; an array of
 * scalars is joined with {@code ", "} (the HTTP header attributes), any other
 * nested value and the protocol's own identifiers are left out, but the span's
 * {@code trace_id} of 16 bytes, kept as the hexadecimal attribute
 * {@code trace_id} in place of a sender's own attribute of that name (E2.9).
 * The {@code service.name} of a resource is given to each of its spans that
 * does not carry its own (E2.4); the resource's other attributes are counted
 * and left out. Walks the stream as it comes, field by field, never holding the
 * export, a span nor an attribute as protocol objects, and skips what it leaves
 * out without reading it: what it keeps is what it answers, about 45 bytes a
 * span and 115 an attribute or array element beyond their text. Their number is
 * bounded by the bytes read (§11 Innocuité): at most {@value #LEAST} plus one
 * span per {@value #BYTES_PER_SPAN} bytes and one attribute or array element
 * per {@value #BYTES_PER_ATTRIBUTE} bytes, which any real export stays well
 * within (a Collector's batch of 8 192 spans of 15 attributes among them), so
 * that an export of tiny attributes weighs at most about six times its bytes;
 * beyond, {@link TracesTooLarge}. Refuses a payload that is not such an export
 * with {@link TracesNotReadable}. The caller bounds the stream.
 */
public final class OtlpProtobufTraces {
   static final int LEAST = 4_096;
   static final int BYTES_PER_SPAN = 48;
   static final int BYTES_PER_ATTRIBUTE = 24;
   private static final String JOINED = ", ";
   private static final int RESOURCE_SPANS = tag(1, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int RESOURCE = tag(1, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int RESOURCE_ATTRIBUTE = tag(1, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int SCOPE_SPANS = tag(2, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int SPAN = tag(2, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int TRACE_ID = tag(1, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int TRACE_ID_BYTES = 16;
   private static final int KIND = tag(6, WireFormat.WIRETYPE_VARINT);
   private static final int ATTRIBUTE = tag(9, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int KEY = tag(1, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int VALUE = tag(2, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int STRING_VALUE = tag(1, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int BOOL_VALUE = tag(2, WireFormat.WIRETYPE_VARINT);
   private static final int INT_VALUE = tag(3, WireFormat.WIRETYPE_VARINT);
   private static final int DOUBLE_VALUE = tag(4, WireFormat.WIRETYPE_FIXED64);
   private static final int ARRAY_VALUE = tag(5, WireFormat.WIRETYPE_LENGTH_DELIMITED);
   private static final int ELEMENT = tag(1, WireFormat.WIRETYPE_LENGTH_DELIMITED);

   /** The spans of the protobuf export this stream holds, read as it comes. */
   public List<Span> spans(InputStream payload) {
      try {
         Read read = new Read(CodedInputStream.newInstance(payload));
         read.fields(RESOURCE_SPANS, read::resourceSpans);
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
      private final List<KeptSpan> spans = new ArrayList<>();
      private long attributes;

      Read(CodedInputStream input) {
         this.input = input;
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
         for (int read = next(); read != 0; read = next()) {
            if (read == RESOURCE) {
               nested(() -> fields(RESOURCE_ATTRIBUTE, () -> attribute(resource)));
               continue;
            }
            if (read == SCOPE_SPANS) {
               nested(() -> fields(SPAN, this::span));
               continue;
            }
            input.skipField(read);
         }
         KeptSpan.serve(spans.subList(first, spans.size()), resource);
      }

      void fields(int tag, Fields nested) throws IOException {
         for (int read = next(); read != 0; read = next()) {
            if (read == tag) {
               nested(nested);
               continue;
            }
            input.skipField(read);
         }
      }

      void span() throws IOException {
         if (spans.size() >= LEAST + input.getTotalBytesRead() / BYTES_PER_SPAN) {
            throw new TracesTooLarge("spans");
         }
         int kind = 0;
         Optional<String> trace = Optional.empty();
         Map<String, String> texts = new LinkedHashMap<>();
         for (int read = next(); read != 0; read = next()) {
            if (read == KIND) {
               kind = input.readEnum();
               continue;
            }
            if (read == TRACE_ID) {
               trace = traceId();
               continue;
            }
            if (read == ATTRIBUTE) {
               nested(() -> attribute(texts));
               continue;
            }
            input.skipField(read);
         }
         spans.add(new KeptSpan(kind(kind), KeptSpan.traced(texts, trace)));
      }

      /**
       * The span's trace id as hexadecimal text, when it holds 16 bytes; any other
       * length is skipped unread (E2.9).
       */
      private Optional<String> traceId() throws IOException {
         int length = input.readRawVarint32();
         if (length != TRACE_ID_BYTES) {
            input.skipRawBytes(length);
            return Optional.empty();
         }
         return Optional.of(HexFormat.of().formatHex(input.readRawBytes(length)));
      }

      private void attribute(Map<String, String> texts) throws IOException {
         counted();
         String key = "";
         Optional<String> text = Optional.empty();
         for (int read = next(); read != 0; read = next()) {
            if (read == KEY) {
               key = input.readStringRequireUtf8();
               continue;
            }
            if (read == VALUE) {
               text = value(true);
               continue;
            }
            input.skipField(read);
         }
         String name = key;
         text.ifPresent(value -> texts.putIfAbsent(name, value));
      }

      /**
       * The text of an {@code AnyValue}; an array's only at the attribute's level.
       */
      private Optional<String> value(boolean arrays) throws IOException {
         int outer = input.pushLimit(input.readRawVarint32());
         Optional<String> text = Optional.empty();
         for (int read = next(); read != 0; read = next()) {
            if (read == ARRAY_VALUE && arrays) {
               text = Optional.of(array());
               continue;
            }
            Optional<String> scalar = scalar(read);
            if (scalar.isEmpty()) {
               input.skipField(read);
               continue;
            }
            text = scalar;
         }
         input.popLimit(outer);
         return text;
      }

      private Optional<String> scalar(int read) throws IOException {
         if (read == STRING_VALUE) {
            return Optional.of(input.readStringRequireUtf8());
         }
         if (read == BOOL_VALUE) {
            return Optional.of(String.valueOf(input.readBool()));
         }
         if (read == INT_VALUE) {
            return Optional.of(String.valueOf(input.readInt64()));
         }
         if (read == DOUBLE_VALUE) {
            return Optional.of(String.valueOf(input.readDouble()));
         }
         return Optional.empty();
      }

      /** The scalar elements of an array joined, each element counted. */
      private String array() throws IOException {
         StringJoiner joined = new StringJoiner(JOINED);
         int outer = input.pushLimit(input.readRawVarint32());
         for (int read = next(); read != 0; read = next()) {
            if (read == ELEMENT) {
               counted();
               value(false).ifPresent(joined::add);
               continue;
            }
            input.skipField(read);
         }
         input.popLimit(outer);
         return joined.toString();
      }

      private void counted() {
         attributes++;
         if (attributes > LEAST + input.getTotalBytesRead() / BYTES_PER_ATTRIBUTE) {
            throw new TracesTooLarge("attributes");
         }
      }

      private void nested(Fields nested) throws IOException {
         int outer = input.pushLimit(input.readRawVarint32());
         nested.read();
         input.popLimit(outer);
      }

      /** The next tag, none at the end; OTLP has no group, whose tags are refused. */
      private int next() throws IOException {
         int read = input.readTag();
         int wireType = WireFormat.getTagWireType(read);
         if (read != 0 && (wireType == WireFormat.WIRETYPE_START_GROUP || wireType == WireFormat.WIRETYPE_END_GROUP)) {
            throw new IOException("A group in an OTLP export");
         }
         return read;
      }
   }

   /** The tag of a field on the wire: its number and its wire type. */
   private static int tag(int field, int wireType) {
      return field << 3 | wireType;
   }

   /** The span kind of its number in OTLP; unspecified for any other. */
   static SpanKind kind(int kind) {
      return switch (kind) {
         case 1 -> SpanKind.INTERNAL;
         case 2 -> SpanKind.SERVER;
         case 3 -> SpanKind.CLIENT;
         case 4 -> SpanKind.PRODUCER;
         case 5 -> SpanKind.CONSUMER;
         default -> SpanKind.UNSPECIFIED;
      };
   }
}
