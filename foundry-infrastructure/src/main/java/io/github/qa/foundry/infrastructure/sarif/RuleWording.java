package io.github.qa.foundry.infrastructure.sarif;

import io.github.qa.foundry.domain.contract.RuleIdentity;
import java.util.List;

/**
 * The words of an audit rule, from the message files of the entry point that
 * writes the report (E1.21): the core returns a rule and its arguments, never
 * text.
 */
public interface RuleWording {
   /** The rule's name: « Unresolved reference ». */
   String title(RuleIdentity rule);

   /**
    * The finding as a person reads it: « Unresolved reference
    * #/components/schemas/Adress ».
    */
   String message(RuleIdentity rule, List<String> arguments);

   /** Why the rule matters. */
   String explanation(RuleIdentity rule);
}
