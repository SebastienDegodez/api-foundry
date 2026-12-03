package io.github.qa.foundry.infrastructure.otlp;

import io.github.qa.foundry.application.traffic.port.TraceEncoding;
import io.github.qa.foundry.application.traffic.port.TraceReader;
import io.github.qa.foundry.domain.traffic.Span;
import java.io.InputStream;
import java.util.List;

/**
 * The anti-corruption layer of OTLP (E2.1): an export read in its encoding,
 * protobuf by {@link OtlpProtobufTraces} (gRPC and HTTP/protobuf), JSON by
 * {@link OtlpJsonTraces} (HTTP/JSON); both give the same spans of the same
 * export, under the same bounds.
 */
public final class OtlpTraces implements TraceReader {
   private final OtlpProtobufTraces protobuf = new OtlpProtobufTraces();
   private final OtlpJsonTraces json = new OtlpJsonTraces();

   @Override
   public List<Span> spans(TraceEncoding encoding, InputStream payload) {
      return switch (encoding) {
         case PROTOBUF -> protobuf.spans(payload);
         case JSON -> json.spans(payload);
      };
   }
}
