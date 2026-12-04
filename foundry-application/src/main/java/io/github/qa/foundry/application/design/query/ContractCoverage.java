package io.github.qa.foundry.application.design.query;

import java.util.List;

/**
 * Read model of {@link MeasureContractCoverage} (E2.18, E2.10): the window the
 * traffic covers, in days, and for each contract the team space owns or shares
 * the operations it documents that no call matched, the operations and query
 * parameters the calls used that it does not document, and what was not listed;
 * the sources that did not answer. No score, no alert.
 */
public record ContractCoverage(long windowDays, List<ApiCoverage> apis, List<String> unreached) {
   /** An operation nobody called is never reported (E2.10). */
   public static final String NOT_REPORTED = "not-reported";
   /**
    * The action of an undocumented operation: its addition, shown, never written.
    */
   public static final String PROPOSE_ADDITION = "propose-addition";

   public ContractCoverage {
      apis = List.copyOf(apis);
      unreached = List.copyOf(unreached);
   }

   /** The coverage of one contract. */
   public record ApiCoverage(String apiName, String apiVersion, String source, List<UnobservedView> unobserved,
         List<UndocumentedOperationView> undocumented, List<UndocumentedParameterView> parameters,
         List<OmittedView> omitted) {
      public ApiCoverage {
         unobserved = List.copyOf(unobserved);
         undocumented = List.copyOf(undocumented);
         parameters = List.copyOf(parameters);
         omitted = List.copyOf(omitted);
      }
   }

   /** A documented operation no call matched: {@code DELETE /orders/{orderId}}. */
   public record UnobservedView(String operation, String impact) {
   }

   /**
    * An operation the calls of a bound flow used and the contract does not
    * document: its method, the pattern of its path and its status, its path
    * parameters, its calls and its action.
    */
   public record UndocumentedOperationView(String method, String pattern, String status, List<String> parameters,
         int calls, String action) {
      public UndocumentedOperationView {
         parameters = List.copyOf(parameters);
      }
   }

   /**
    * A query parameter an operation does not declare: the calls that carried it,
    * of the calls of the operation.
    */
   public record UndocumentedParameterView(String operation, String name, int calls, int of) {
   }

   /** What was not listed, by kind ({@code withheld-parameter}), and how much. */
   public record OmittedView(String kind, int count) {
   }
}
