package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.contract.api.FindingCorrectionView;
import io.github.qa.foundry.application.proposal.port.ContractUpdateWording;
import io.github.qa.foundry.domain.shared.Language;
import java.util.ArrayList;
import java.util.List;
import java.util.function.Predicate;

/**
 * The words of the pull request that updates a contract to its traffic, read
 * from the message file of the team space's language (E2.10, E2.13, E1.21):
 * each change explained divergence by divergence, then those left as they are
 * and why, then the compatibility of the updated contract and its suggested
 * version (E1.14), then who asked. Every text read from the contract or the
 * traffic (its path, operations, fields and values) is written as code on one
 * line, its own backticks removed, so that neither can write Markdown, a link
 * or an {@code @mention} into the pull request.
 */
final class MessagesContractUpdateWording implements ContractUpdateWording {
   @Override
   public String title(Language language, String path) {
      return Messages.text(language, "pr.update.title", path);
   }

   @Override
   public String body(Language language, String author, ContractCorrection correction,
         ContractCompatibility compatibility) {
      List<String> lines = new ArrayList<>();
      lines.add(Messages.text(language, "pr.update.intro", MessagesContractCorrectionWording.code(correction.path()),
            author));
      section(lines, language, "pr.correction.corrected", correction, FindingCorrectionView::corrected);
      section(lines, language, "pr.correction.left", correction, Predicate.not(FindingCorrectionView::corrected));
      lines.add("");
      lines.add(MessagesContractCorrectionWording.compatibility(language, compatibility));
      lines.add("");
      lines.add(Messages.text(language, "pr.update.outro"));
      return String.join("\n", lines);
   }

   private static void section(List<String> lines, Language language, String heading, ContractCorrection correction,
         Predicate<FindingCorrectionView> kept) {
      List<FindingCorrectionView> items = correction.corrections().stream().filter(kept).toList();
      if (items.isEmpty()) {
         return;
      }
      lines.add("");
      lines.add(Messages.text(language, heading));
      items.forEach(item -> lines.add(Messages.text(language, "pr.update.item",
            Messages.text(language, "ui.audit.rule." + item.rule(),
                  item.arguments().stream().map(MessagesContractCorrectionWording::code).toArray()),
            MessagesContractCorrectionWording.code(item.site()), outcome(language, item), item.citation())));
   }

   private static String outcome(Language language, FindingCorrectionView item) {
      if (item.corrected()) {
         return Messages.text(language, "ui.correction.change." + item.rule(),
               MessagesContractCorrectionWording.code(item.correction()));
      }
      return Messages.text(language, "ui.correction.reason." + item.outcome());
   }
}
