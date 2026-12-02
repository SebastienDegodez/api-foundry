package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.query.DeliveryPreview;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.Language;
import java.util.List;
import java.util.Locale;

/**
 * The preview of a delivery as JSON (E1.10): the files with their line counts
 * and diff, each change with its reason and versioned algorithm, and the checks
 * in the request's language.
 */
public record DeliveryPreviewView(String proposalId, String api, List<FileView> files, List<ChangeView> changes,
      DeliveryVerdictView checks, boolean approved) {

   /** A file: its path, its added and removed lines and its diff. */
   public record FileView(String path, int addedLines, int removedLines, List<LineView> diff) {
   }

   /** A line of a diff: {@code added}, {@code removed} or {@code unchanged}. */
   public record LineView(String kind, String text) {
   }

   /** A change: its item, its reason, its versioned algorithm and its severity. */
   public record ChangeView(String operation, String itemName, String reason, String algorithm, String severity) {
   }

   static DeliveryPreviewView of(DeliveryPreview preview, Language language) {
      return new DeliveryPreviewView(preview.proposalId().value(),
            preview.subject() == null ? null : preview.subject().api().displayName(),
            preview.files().stream().map(DeliveryPreviewView::file).toList(),
            preview.changes().stream().map(DeliveryPreviewView::change).toList(),
            DeliveryVerdictView.of(preview.checks(), language), preview.approved());
   }

   private static FileView file(DeliveryPreview.FilePreview file) {
      return new FileView(file.path(), file.addedLines(), file.removedLines(), file.diff().stream()
            .map(line -> new LineView(line.kind().name().toLowerCase(Locale.ROOT), line.text())).toList());
   }

   private static ChangeView change(DeliveryPreview.Change change) {
      return new ChangeView(change.item().operation().value(), change.item().itemName().value(), change.reason(),
            change.algorithm().map(AlgorithmRef::text).orElse(null), change.severity().name());
   }
}
