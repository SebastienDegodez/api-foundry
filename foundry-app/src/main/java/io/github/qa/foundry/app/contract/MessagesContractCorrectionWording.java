package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.contract.api.FindingCorrectionView;
import io.github.qa.foundry.application.proposal.port.ContractCorrectionWording;
import io.github.qa.foundry.domain.shared.Language;
import java.util.ArrayList;
import java.util.List;
import java.util.function.Predicate;

/**
 * The words of the pull request of a contract correction, read from the message
 * file of the team space's language (E1.9, E1.21): each change explained
 * finding by finding with the rule's own message, then the findings left as
 * they are and why, then the compatibility of the corrected contract and its
 * suggested version (E1.14). Every text read from the contract (its path,
 * references, operations and names) is written as code on one line, its own
 * backticks removed, so that a contract can never write Markdown, a link or an
 * {@code @mention} into the pull request.
 */
final class MessagesContractCorrectionWording implements ContractCorrectionWording {
   @Override
   public String title(Language language, String path) {
      return Messages.text(language, "pr.correction.title", path);
   }

   @Override
   public String body(Language language, String author, ContractCorrection correction,
         ContractCompatibility compatibility) {
      List<String> lines = new ArrayList<>();
      lines.add(Messages.text(language, "pr.correction.intro", code(correction.path()), author));
      section(lines, language, "pr.correction.corrected", correction, FindingCorrectionView::corrected);
      section(lines, language, "pr.correction.left", correction, Predicate.not(FindingCorrectionView::corrected));
      lines.add("");
      lines.add(compatibility(language, compatibility));
      lines.add("");
      lines.add(Messages.text(language, "pr.correction.outro"));
      return String.join("\n", lines);
   }

   /**
    * « Compatibility (diff.classifier v1): Breaking, version 1.3.0 → 2.0.0
    * suggested. » (E1.14); the version is the contract's own text, written as
    * code.
    */
   private static String compatibility(Language language, ContractCompatibility compatibility) {
      if (compatibility.compatibility().equals("unavailable")) {
         return Messages.text(language, "pr.correction.compatibility.unavailable", compatibility.algorithm());
      }
      String verdict = Messages.text(language, "ui.compatibility.verdict." + compatibility.compatibility());
      if (compatibility.suggestedVersion().isEmpty()) {
         return Messages.text(language, "pr.correction.compatibility.noVersion", compatibility.algorithm(), verdict,
               code(compatibility.currentVersion()));
      }
      return Messages.text(language, "pr.correction.compatibility", compatibility.algorithm(), verdict,
            code(compatibility.currentVersion()), code(compatibility.suggestedVersion()));
   }

   private static void section(List<String> lines, Language language, String heading, ContractCorrection correction,
         Predicate<FindingCorrectionView> kept) {
      List<FindingCorrectionView> items = correction.corrections().stream().filter(kept).toList();
      if (items.isEmpty()) {
         return;
      }
      lines.add("");
      lines.add(Messages.text(language, heading));
      items.forEach(item -> lines.add(Messages.text(language, "pr.correction.item", String.valueOf(item.line()),
            Messages.text(language, "ui.audit.rule." + item.rule(),
                  item.arguments().stream().map(MessagesContractCorrectionWording::code).toArray()),
            place(language, item), outcome(language, item), item.citation())));
   }

   private static String place(Language language, FindingCorrectionView item) {
      if (item.places() > 1) {
         return Messages.text(language, "ui.audit.where.operations", item.places());
      }
      return code(item.site());
   }

   private static String outcome(Language language, FindingCorrectionView item) {
      if (item.corrected()) {
         return Messages.text(language, "ui.correction.change." + item.rule(), code(item.correction()));
      }
      return Messages.text(language, "ui.correction.reason." + item.outcome());
   }

   static String code(String text) {
      return "`" + text.replace("`", "").replaceAll("[\\r\\n\\u0085\\u2028\\u2029]+", " ") + "`";
   }
}
