package io.github.qa.foundry.application.feature.contractcorrection;

import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.DeclaredResponse;
import io.github.qa.foundry.domain.contract.DeclaredResponses;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.OperationOutline;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyName;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.contract.Reference;
import io.github.qa.foundry.domain.contract.ResponseBody;
import io.github.qa.foundry.domain.contract.Site;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;
import java.util.Set;

/**
 * The reference contract of the correction,
 * {@code reference/order-api-1.3-correction/openapi.yaml} (75 commented lines,
 * an extension {@code x-microcks-operation}, four {@code $ref} to
 * {@code common.yaml}, the reference {@code #/components/schemas/Adress} at
 * line 24 and {@code POST /orders} without 4xx response), its corrected version
 * {@code openapi.corrected.yaml}, the variants the scenarios start from, and
 * their outlines as the {@code ContractOutlines} gateway reads them (the
 * infrastructure test proves the same operations and references at the same
 * lines).
 */
public final class CorrectedContracts {
   public static final ApiIdentity ORDER_API = ApiIdentity.of("Order API", "1.3");
   static final Site POST_ORDERS = Site.operation(new OperationKey("POST /orders"));
   static final Site GET_ORDER = Site.operation(new OperationKey("GET /orders/{orderId}"));
   static final Site GET_SHIPMENTS = Site.operation(new OperationKey("GET /shipments"));
   public static final String ADRESS = "#/components/schemas/Adress";
   public static final String ADDRESS = "#/components/schemas/Address";
   static final int REFERENCE_LINE = 24;
   static final int POST_LINE = 10;
   static final int LAST_RESPONSE_LINE = 36;
   static final String DATASET = "reference/order-api-1.3-correction/";
   /** A contract of Microcks whose defects Foundry cannot all correct. */
   static final String PARCEL_API = "contrat Order API 1.3 dont la référence Parcel n'a pas de voisin";

   private CorrectedContracts() {
   }

   /** The reference contract: both defects. */
   public static String withBothDefects() {
      return text("openapi.yaml");
   }

   /** The corrected version of every variant. */
   public static String corrected() {
      return text("openapi.corrected.yaml");
   }

   /** Only the reference is wrong: {@code POST /orders} declares its 400. */
   static String withTheReferenceOnly() {
      List<String> lines = new ArrayList<>(corrected().lines().toList());
      lines.set(REFERENCE_LINE - 1, lines.get(REFERENCE_LINE - 1).replace(ADDRESS, ADRESS));
      return String.join("\n", lines);
   }

   /** Only {@code POST /orders} lacks a 4xx: the reference is right. */
   static String withoutErrorResponse() {
      List<String> lines = new ArrayList<>(withBothDefects().lines().toList());
      lines.set(REFERENCE_LINE - 1, lines.get(REFERENCE_LINE - 1).replace(ADRESS, ADDRESS));
      return String.join("\n", lines);
   }

   /** The reference contract with two comment lines added on top. */
   static String shifted() {
      return "# Moved by a later commit.\n# Every line is now two lines further.\n" + withBothDefects();
   }

   /**
    * The outline of a variant: its lines shifted by {@code shift}, the reference
    * of line 24 as written, and whether {@code POST /orders} declares its 400.
    */
   public static ContractOutline outline(int shift, String written, boolean declares400) {
      int moved = declares400 ? 2 : 0;
      List<DeclaredResponse> created = new ArrayList<>(List.of(new DeclaredResponse("201", ResponseBody.WITH_EXAMPLE)));
      if (declares400) {
         created.add(new DeclaredResponse("400", ResponseBody.NONE));
      }
      OperationOutlines operations = new OperationOutlines(
            List.of(new OperationOutline(Location.of(POST_ORDERS, POST_LINE + shift), new DeclaredResponses(created)),
                  new OperationOutline(Location.of(GET_ORDER, 38 + moved + shift),
                        new DeclaredResponses(List.of(new DeclaredResponse("200", ResponseBody.WITH_EXAMPLE),
                              new DeclaredResponse("404", ResponseBody.NONE),
                              new DeclaredResponse("410", ResponseBody.NONE))))));
      ContractReferences references = new ContractReferences(
            List.of(reference("common.yaml#/components/schemas/CustomerId", POST_ORDERS, 22 + shift),
                  reference(written, POST_ORDERS, REFERENCE_LINE + shift),
                  reference("#/components/schemas/Order", POST_ORDERS, 31 + shift),
                  reference("common.yaml#/components/parameters/OrderId", GET_ORDER, 41 + moved + shift),
                  reference("#/components/schemas/Order", GET_ORDER, 48 + moved + shift),
                  reference("common.yaml#/components/responses/NotFound", GET_ORDER, 55 + moved + shift),
                  reference("common.yaml#/components/responses/Gone", GET_ORDER, 58 + moved + shift)),
            Set.of("#/components", "#/components/schemas", ADDRESS, ADDRESS + "/properties",
                  "#/components/schemas/Order", "#/components/schemas/Order/properties"));
      return new ContractOutline(ORDER_API,
            new OutlineBody(operations, new ContractTerms(references, new PropertyNames(List.of()))));
   }

   /**
    * The contract of {@link #PARCEL_API}: a reference no schema is close to,
    * {@code POST /orders} without 4xx, no example, {@code orderId} /
    * {@code order_id}.
    */
   static ContractOutline parcelApi() {
      OperationOutlines operations = new OperationOutlines(List.of(
            new OperationOutline(Location.of(POST_ORDERS, 8),
                  new DeclaredResponses(List.of(new DeclaredResponse("201", ResponseBody.WITHOUT_EXAMPLE)))),
            new OperationOutline(Location.of(GET_SHIPMENTS, 30),
                  new DeclaredResponses(List.of(new DeclaredResponse("200", ResponseBody.WITHOUT_EXAMPLE),
                        new DeclaredResponse("400", ResponseBody.NONE))))));
      ContractReferences references = new ContractReferences(
            List.of(reference("#/components/schemas/Parcel", POST_ORDERS, 20)),
            Set.of("#/components", "#/components/schemas", ADDRESS, "#/components/schemas/Order"));
      PropertyNames names = new PropertyNames(List.of(new PropertyName("orderId", Location.of(POST_ORDERS, 15)),
            new PropertyName("order_id", Location.of(GET_SHIPMENTS, 33))));
      return new ContractOutline(ORDER_API, new OutlineBody(operations, new ContractTerms(references, names)));
   }

   private static Reference reference(String target, Site site, int line) {
      return new Reference(target, Location.of(site, line));
   }

   private static String text(String file) {
      try (InputStream resource = CorrectedContracts.class.getClassLoader().getResourceAsStream(DATASET + file)) {
         return new String(resource.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
