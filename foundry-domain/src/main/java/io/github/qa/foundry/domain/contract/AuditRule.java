package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.Optional;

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

   /**
    * The OWASP API Top 10 category a security rule is inspired by (E1.18); none
    * for the other rules.
    */
   default Optional<OwaspCategory> category() {
      return Optional.empty();
   }
}
