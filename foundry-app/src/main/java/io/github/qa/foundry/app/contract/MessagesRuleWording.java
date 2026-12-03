package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.infrastructure.sarif.RuleWording;
import java.util.List;

/**
 * The words of each audit rule in one language, from the message files (E1.21):
 * the same {@code ui.audit.rule.*} keys the Audit screen shows.
 */
record MessagesRuleWording(Language language) implements RuleWording {
   @Override
   public String title(RuleIdentity rule) {
      return Messages.text(language, "ui.audit.title." + rule.id());
   }

   @Override
   public String message(RuleIdentity rule, List<String> arguments) {
      return Messages.text(language, "ui.audit.rule." + rule.id(), arguments.toArray());
   }

   @Override
   public String explanation(RuleIdentity rule) {
      return Messages.text(language, "ui.audit.why." + rule.id());
   }
}
