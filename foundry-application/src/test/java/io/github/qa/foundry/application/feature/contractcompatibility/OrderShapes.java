package io.github.qa.foundry.application.feature.contractcompatibility;

import io.github.qa.foundry.domain.contract.ContractShape;
import io.github.qa.foundry.domain.contract.ContractVersion;
import io.github.qa.foundry.domain.contract.Facet;
import io.github.qa.foundry.domain.contract.FacetKind;
import io.github.qa.foundry.domain.contract.FactPlace;
import io.github.qa.foundry.domain.contract.ShapeFact;
import io.github.qa.foundry.domain.contract.ShapeFacts;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;

/**
 * The reference contracts of the compatibility,
 * {@code reference/order-api-1.3-compatibility/}: Order API 1.3.0
 * ({@code openapi.yaml}), whose creation of an order requires
 * {@code customer.id} and {@code customer.email} and whose responses give a
 * {@code status} PENDING or PAID, and the versions Foundry may propose; and
 * their shapes as the {@code ContractShapes} gateway reads them (the
 * infrastructure test classifies the same files read by swagger-parser).
 */
final class OrderShapes {
   static final String DATASET = "reference/order-api-1.3-compatibility/";
   private static final OperationKey CREATE = new OperationKey("POST /orders");
   private static final OperationKey READ = new OperationKey("GET /orders/{orderId}");

   private OrderShapes() {
   }

   /** A version of Order API: its file and what it changes in the shape. */
   enum Variant {
      CURRENT("openapi.yaml", List.of("PENDING", "PAID"), List.of("id", "email"), true), PAID_REMOVED(
            "paid-removed.yaml", List.of("PENDING"), List.of("id", "email"),
            true), EMAIL_OPTIONAL("email-optional.yaml", List.of("PENDING", "PAID"), List.of("id"),
                  true), SHIPPED_ADDED("shipped-added.yaml", List.of("PENDING", "PAID", "SHIPPED"),
                        List.of("id", "email"), true), PHONE_REQUIRED("phone-required.yaml", List.of("PENDING", "PAID"),
                              List.of("id", "email", "phone"), true), READ_REMOVED("read-removed.yaml",
                                    List.of("PENDING", "PAID"), List.of("id", "email"),
                                    false), DESCRIPTION_CHANGED("description-changed.yaml", List.of("PENDING", "PAID"),
                                          List.of("id", "email"), true);

      private final String file;
      private final List<String> statuses;
      private final List<String> required;
      private final boolean read;

      Variant(String file, List<String> statuses, List<String> required, boolean read) {
         this.file = file;
         this.statuses = statuses;
         this.required = required;
         this.read = read;
      }

      /** Its text, with the version written as given. */
      String text(String version) {
         return OrderShapes.text(file).replace("version: 1.3.0", "version: " + version);
      }

      ContractShape shape(String version) {
         List<ShapeFact> facts = new ArrayList<>();
         FactPlace create = FactPlace.of(CREATE);
         facts.add(fact(create, FacetKind.OPERATION));
         creation(facts, create.request().then("body"));
         facts.add(fact(create.response("201"), FacetKind.RESPONSE));
         order(facts, create.response("201").then("body"));
         if (read) {
            FactPlace reading = FactPlace.of(READ);
            facts.add(fact(reading, FacetKind.OPERATION));
            FactPlace identifier = reading.request().then("path").then("orderId");
            facts.addAll(List.of(fact(identifier, FacetKind.PARAMETER), fact(identifier, FacetKind.REQUIRED),
                  valued(identifier, FacetKind.TYPE, "string")));
            facts.add(fact(reading.response("200"), FacetKind.RESPONSE));
            order(facts, reading.response("200").then("body"));
            facts.add(fact(reading.response("404"), FacetKind.RESPONSE));
         }
         return new ContractShape(new ContractVersion(version), new ShapeFacts(facts));
      }

      private void creation(List<ShapeFact> facts, FactPlace body) {
         facts.addAll(List.of(fact(body, FacetKind.REQUIRED), valued(body, FacetKind.TYPE, "object")));
         FactPlace customer = body.then("customer");
         facts.addAll(List.of(fact(customer, FacetKind.PROPERTY), fact(customer, FacetKind.REQUIRED),
               valued(customer, FacetKind.TYPE, "object")));
         for (String name : List.of("id", "email", "phone")) {
            customerProperty(facts, customer.then(name), name);
         }
      }

      private void customerProperty(List<ShapeFact> facts, FactPlace property, String name) {
         if (!required.contains(name) && name.equals("phone")) {
            return;
         }
         facts.addAll(List.of(fact(property, FacetKind.PROPERTY), valued(property, FacetKind.TYPE, "string")));
         if (required.contains(name)) {
            facts.add(fact(property, FacetKind.REQUIRED));
         }
      }

      private void order(List<ShapeFact> facts, FactPlace body) {
         facts.add(valued(body, FacetKind.TYPE, "object"));
         facts.addAll(List.of(fact(body.then("orderId"), FacetKind.PROPERTY),
               valued(body.then("orderId"), FacetKind.TYPE, "string"), fact(body.then("status"), FacetKind.PROPERTY),
               valued(body.then("status"), FacetKind.TYPE, "string"),
               fact(body.then("status"), FacetKind.ENUMERATION)));
         statuses.forEach(status -> facts.add(valued(body.then("status"), FacetKind.ENUM_VALUE, status)));
      }
   }

   private static ShapeFact fact(FactPlace place, FacetKind kind) {
      return new ShapeFact(place, Facet.of(kind));
   }

   private static ShapeFact valued(FactPlace place, FacetKind kind, String value) {
      return new ShapeFact(place, new Facet(kind, value));
   }

   private static String text(String file) {
      try (InputStream resource = OrderShapes.class.getClassLoader().getResourceAsStream(DATASET + file)) {
         return new String(resource.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
