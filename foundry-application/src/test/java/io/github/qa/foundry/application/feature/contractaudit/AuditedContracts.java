package io.github.qa.foundry.application.feature.contractaudit;

import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.DeclaredResponse;
import io.github.qa.foundry.domain.contract.DeclaredResponses;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.OperationDeclaration;
import io.github.qa.foundry.domain.contract.OperationOutline;
import io.github.qa.foundry.domain.contract.OperationTrait;
import io.github.qa.foundry.domain.contract.OperationTraits;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyName;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.contract.Reference;
import io.github.qa.foundry.domain.contract.ResponseBody;
import io.github.qa.foundry.domain.contract.Site;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Set;

/**
 * The outlines of the reference contracts of the audit, as the
 * {@code ContractOutlines} gateway reads them from
 * {@code reference/order-api-1.3-audit/order-api.yaml} and
 * {@code reference/payment-api-2.1-audit/payment-api.yaml} (the infrastructure
 * test proves the gateway reads the same operations, responses, references and
 * names at the same lines; the declared pointers are those the rules look up).
 */
final class AuditedContracts {
   static final String ORDER_API = "contrat Order API 1.3 avec quatre défauts";
   static final String PAYMENT_API = "contrat Payment API 2.1 sans défaut";
   static final String CLAIMS_API = "contrat Claims API 0.9 dont une opération n'a aucun schéma de sécurité";
   static final Site POST_ORDERS = Site.operation(new OperationKey("POST /orders"));
   static final Site GET_ORDER = Site.operation(new OperationKey("GET /orders/{orderId}"));
   static final Site GET_SHIPMENTS = Site.operation(new OperationKey("GET /shipments"));
   static final Site GET_PAYMENT = Site.operation(new OperationKey("GET /payments/{paymentId}"));

   private AuditedContracts() {
   }

   /**
    * Order API 1.3: an unresolved reference, no 4xx, no example, orderId /
    * order_id.
    */
   static ContractOutline orderApi() {
      OperationOutlines operations = new OperationOutlines(
            List.of(operation(POST_ORDERS, 8, response("201", ResponseBody.WITH_EXAMPLE)),
                  operation(GET_ORDER, 35, response("200", ResponseBody.WITHOUT_EXAMPLE),
                        response("404", ResponseBody.NONE)),
                  operation(GET_SHIPMENTS, 53, response("200", ResponseBody.WITH_EXAMPLE),
                        response("400", ResponseBody.NONE))));
      ContractReferences references = new ContractReferences(
            List.of(new Reference("#/components/schemas/Adress", Location.of(POST_ORDERS, 20)),
                  new Reference("#/components/schemas/Order", Location.of(POST_ORDERS, 27)),
                  new Reference("#/components/schemas/Order", Location.of(GET_ORDER, 49)),
                  new Reference("#/components/schemas/Shipment", Location.of(GET_SHIPMENTS, 69))),
            Set.of("#/components", "#/components/schemas", "#/components/schemas/Address", "#/components/schemas/Order",
                  "#/components/schemas/Shipment"));
      PropertyNames names = new PropertyNames(List.of(name("customerId", POST_ORDERS, 17),
            name("shippingAddress", POST_ORDERS, 19), name("orderId", GET_ORDER, 38),
            name("order_id", GET_SHIPMENTS, 56), name("street", component("Address"), 82),
            name("city", component("Address"), 84), name("orderId", component("Order"), 89),
            name("customerId", component("Order"), 91), name("status", component("Order"), 93),
            name("carrier", component("Shipment"), 98), name("trackingCode", component("Shipment"), 100)));
      return new ContractOutline(ApiIdentity.of("Order API", "1.3"),
            new OutlineBody(operations, new ContractTerms(references, names)));
   }

   /** Payment API 2.1: no defect. */
   static ContractOutline paymentApi() {
      OperationOutlines operations = new OperationOutlines(List.of(
            operation(GET_PAYMENT, 8, response("200", ResponseBody.WITH_EXAMPLE), response("404", ResponseBody.NONE))));
      ContractReferences references = new ContractReferences(
            List.of(new Reference("#/components/schemas/Payment", Location.of(GET_PAYMENT, 22))),
            Set.of("#/components", "#/components/schemas", "#/components/schemas/Payment"));
      PropertyNames names = new PropertyNames(List.of(name("paymentId", GET_PAYMENT, 11),
            name("paymentId", component("Payment"), 35), name("amount", component("Payment"), 37)));
      return new ContractOutline(ApiIdentity.of("Payment API", "2.1"),
            new OutlineBody(operations, new ContractTerms(references, names)));
   }

   /**
    * Claims API 0.9: GET /claims/{claimId} declares no security scheme, and no
    * security requirement applies to it.
    */
   static ContractOutline claimsApi() {
      Site getClaim = Site.operation(new OperationKey("GET /claims/{claimId}"));
      OperationOutlines operations = new OperationOutlines(List.of(new OperationOutline(Location.of(getClaim, 8),
            new OperationDeclaration(
                  new DeclaredResponses(List.of(response("200", ResponseBody.WITH_EXAMPLE),
                        response("403", ResponseBody.NONE), response("404", ResponseBody.NONE))),
                  new OperationTraits(Set.of(OperationTrait.UNSECURED))))));
      return new ContractOutline(ApiIdentity.of("Claims API", "0.9"),
            new OutlineBody(operations, new ContractTerms(new ContractReferences(List.of(), Set.of()),
                  new PropertyNames(List.of(name("claimId", getClaim, 11))))));
   }

   private static OperationOutline operation(Site site, int line, DeclaredResponse... responses) {
      return new OperationOutline(Location.of(site, line), new DeclaredResponses(List.of(responses)));
   }

   private static DeclaredResponse response(String status, ResponseBody body) {
      return new DeclaredResponse(status, body);
   }

   private static PropertyName name(String spelling, Site site, int line) {
      return new PropertyName(spelling, Location.of(site, line));
   }

   private static Site component(String schema) {
      return Site.component("#/components/schemas/" + schema);
   }
}
