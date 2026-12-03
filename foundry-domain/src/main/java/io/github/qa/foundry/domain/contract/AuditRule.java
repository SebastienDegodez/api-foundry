package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * A deterministic, versioned audit rule (E1.9): pure, no clock, no I/O. Its
 * level is the one it is reported at unless a team sets another (E1.18).
 */
public interface AuditRule {
   RuleDescriptor descriptor();

   RuleLevel level();

   /**
    * What it sees in a contract, in contract order; none when the contract is
    * right.
    */
   List<Observation> observe(ContractOutline contract);
}
