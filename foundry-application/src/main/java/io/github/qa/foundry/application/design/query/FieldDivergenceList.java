package io.github.qa.foundry.application.design.query;

import java.util.List;
import java.util.Optional;

/**
 * Read Model of {@link ListFieldDivergences} (E2.9, E2.11): the algorithm that
 * classifies, its rule catalogue, the divergences of each API the team space
 * owns or shares, operation by operation, and the contract sources that did not
 * answer. No score, no verdict (principle 7).
 */
public record FieldDivergenceList(String algorithm, List<RuleView> rules, List<ApiDivergences> apis,
      List<String> unreached) {
   public FieldDivergenceList {
      rules = List.copyOf(rules);
      apis = List.copyOf(apis);
      unreached = List.copyOf(unreached);
   }

   /** One rule of the catalogue: its impact and its level (E2.11). */
   public record RuleView(String rule, String impact, String level) {
   }

   /**
    * The operations of one API whose calls diverge from its contract, and where
    * that contract was read: its source and its artifact.
    */
   public record ApiDivergences(String apiName, String apiVersion, String source, String artifact,
         List<OperationDivergences> operations) {
      public ApiDivergences {
         operations = List.copyOf(operations);
      }
   }

   /**
    * One operation observed: its calls, the worst impact of its divergences, the
    * divergences listed, those beyond the bound, the calls not read and the names
    * not listed.
    */
   public record OperationDivergences(String operation, int calls, String impact, List<DivergenceView> divergences,
         int unlisted, int unreadCalls, int unnamedFields) {
      public OperationDivergences {
         divergences = List.copyOf(divergences);
      }
   }

   /**
    * One divergence: where it is ({@code request} or a status, its location and
    * field), the rule that found it with its impact and level, the calls concerned
    * of those judged, what the contract declares, the values named and those not,
    * and its evidence traces.
    */
   public record DivergenceView(String part, String location, String field, String rule, String impact, String level,
         int calls, int of, Optional<DeclaredView> declared, List<ValueView> values, int otherValues,
         int withheldValues, List<String> evidence, int unlistedEvidence) {
      public DivergenceView {
         values = List.copyOf(values);
         evidence = List.copyOf(evidence);
      }
   }

   /**
    * What the contract declares of the field: required, its type, its format and
    * at most 10 enumerated values, as JSON.
    */
   public record DeclaredView(boolean required, String type, String format, List<String> enumeration) {
      public DeclaredView {
         enumeration = List.copyOf(enumeration);
      }
   }

   /** One value named, as JSON, and the calls that gave it. */
   public record ValueView(String value, int calls) {
   }
}
