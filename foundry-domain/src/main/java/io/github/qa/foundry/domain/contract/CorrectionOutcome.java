package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * What became of one finding when its contract was corrected (E1.9, E1.15):
 * corrected; or left as it is because no component is close to the reference,
 * because the place is not written in block YAML, because the contract changed
 * since the audit, or because its rule is never corrected automatically; or,
 * for an enumeration the traffic leaves, because none of its values can be
 * named (E2.10, §11 Données); or, for an operation the traffic uses and the
 * contract does not document, because its path pattern is only proposed (E2.12,
 * E2.13).
 */
public enum CorrectionOutcome {
   CORRECTED, NO_CLOSE_COMPONENT, LAYOUT_NOT_SUPPORTED, CONTRACT_CHANGED, RULE_NOT_CORRECTED, VALUES_WITHHELD, PATTERN_NOT_CONFIRMED;

   /** The outcome as written: {@code no-close-component}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
