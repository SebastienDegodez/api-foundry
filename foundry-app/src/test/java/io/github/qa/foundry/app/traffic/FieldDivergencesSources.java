package io.github.qa.foundry.app.traffic;

import com.google.protobuf.ByteString;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.opentelemetry.proto.collector.trace.v1.ExportTraceServiceRequest;
import io.opentelemetry.proto.common.v1.AnyValue;
import io.opentelemetry.proto.common.v1.KeyValue;
import io.opentelemetry.proto.resource.v1.Resource;
import io.opentelemetry.proto.trace.v1.ResourceSpans;
import io.opentelemetry.proto.trace.v1.ScopeSpans;
import io.opentelemetry.proto.trace.v1.Span;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.nio.ByteBuffer;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.stream.IntStream;

/**
 * The contract and the traffic of the field divergence tests (E2.9, E2.11): a
 * Microcks of their own in a container (native image, started once per test
 * JVM), where Order API 1.3 is imported without repository (common), its
 * APIMetadata labelled {@code foundry-service-name: orders-svc}; and the export
 * of divergence-team's Collector: 40 creations of an order by orders-svc, each
 * in its own trace (trace id {@code n} on 32 hexadecimal characters), the first
 * 37 without {@code customer.email}, 12 answered with the status
 * {@code SHIPPED} (the 1st, 2nd, 3rd of each ten), all with the header
 * {@code x-request-id} the contract does not declare and the header
 * {@code x-order-version} it declares; nobody reads an order.
 */
public final class FieldDivergencesSources implements QuarkusTestResourceLifecycleManager {
   static final String TOKEN = "fdy_d1verg3nced1verg3nce";
   static final String CONTRACT = "reference/order-api-1.3-divergences/order-api.yaml";
   static final String METADATA = "reference/order-api-1.3-divergences/order-api-metadata.yaml";
   private static final Set<String> EXPORTED_TO = ConcurrentHashMap.newKeySet();

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", microcks().getHttpEndpoint());
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Ryuk removes it at exit.
   }

   /** The trace id of the n-th creation, as the screen and the API write it. */
   static String trace(int number) {
      return String.format("%032x", number);
   }

   /** The export of divergence-team's Collector, once per receiver port. */
   static void exported(int port) {
      exported(port, TOKEN);
   }

   /**
    * The same export by the Collector of the team space of this token, once per
    * receiver port.
    */
   static void exported(int port, String token) {
      if (!EXPORTED_TO.add(port + " " + token)) {
         return;
      }
      ScopeSpans.Builder scope = ScopeSpans.newBuilder();
      IntStream.rangeClosed(1, 40).forEach(index -> scope.addSpans(creation(index)));
      byte[] export = ExportTraceServiceRequest.newBuilder()
            .addResourceSpans(ResourceSpans.newBuilder()
                  .setResource(Resource.newBuilder().addAttributes(text("service.name", "orders-svc")))
                  .addScopeSpans(scope))
            .build().toByteArray();
      int status = OtlpExports.export(port, token, export).statusCode();
      if (status != 200) {
         throw new IllegalStateException("the export was answered " + status);
      }
   }

   private static Span creation(int index) {
      String customer = index <= 37
            ? "{\"customer\":{\"id\":\"C-1042\"}}"
            : "{\"customer\":{\"id\":\"C-1042\",\"email\":\"lea.durand@example.com\"}}";
      String status = index % 10 < 3 ? "SHIPPED" : "PAID";
      return Span.newBuilder().setName("POST /orders").setKind(Span.SpanKind.SPAN_KIND_SERVER)
            .setTraceId(ByteString.copyFrom(ByteBuffer.allocate(16).putLong(8, index).array()))
            .addAllAttributes(List.of(text("http.request.method", "POST"), text("url.path", "/orders"),
                  KeyValue.newBuilder().setKey("http.response.status_code")
                        .setValue(AnyValue.newBuilder().setIntValue(201)).build(),
                  text("http.request.header.authorization", "Bearer secret-of-ines"),
                  text("http.request.body.content", customer),
                  text("http.response.header.content-type", "application/json"),
                  text("http.response.header.x-request-id", "req-" + index),
                  text("http.response.header.x-order-version", "1"),
                  text("http.response.body.content", "{\"id\":\"O-" + index + "\",\"status\":\"" + status + "\"}")))
            .build();
   }

   private static KeyValue text(String key, String value) {
      return KeyValue.newBuilder().setKey(key).setValue(AnyValue.newBuilder().setStringValue(value)).build();
   }

   static SharedMicrocks microcks() {
      SharedMicrocks microcks = SharedMicrocks.of("field-divergences", SharedMicrocks::nativeImage);
      SharedContainers.once("field-divergences.imported", () -> {
         try {
            microcks.importAsMainArtifact(ReferenceDatasets.path(CONTRACT).toFile());
            microcks.importAsSecondaryArtifact(ReferenceDatasets.path(METADATA).toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import Order API 1.3 into Microcks", e);
         }
      });
      return microcks;
   }
}
