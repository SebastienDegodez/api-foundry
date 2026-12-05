package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.FeatureUpload;
import io.github.qa.foundry.application.design.query.ScenarioFileBounds;
import io.github.qa.foundry.application.design.query.ScenarioFileTooLong;
import io.github.qa.foundry.application.design.query.ScenarioFileWithoutScenario;
import io.github.qa.foundry.application.design.query.TooManyScenarioFiles;
import io.github.qa.foundry.domain.design.FeatureDocument;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * The feature files a person uploads, bounded before a byte is read (§11
 * Innocuité, E1.3): at most {@value ScenarioFileBounds#MOST_FILES} files, none
 * of more bytes than four times the longest file in characters allows (a UTF-8
 * character takes at most four), each refusal naming the file; the bound in
 * characters then applies to the text read ({@link ScenarioFileBounds}).
 */
final class ScenarioUploads {
   private static final long MOST_BYTES = 4L * ScenarioFileBounds.LONGEST_FILE;

   private ScenarioUploads() {
   }

   /**
    * The feature documents of a generation; unreadable or blank files are left
    * out.
    */
   static List<FeatureDocument> documents(List<FileUpload> uploads, List<String> paths) {
      List<FileUpload> files = Optional.ofNullable(uploads).orElse(List.of());
      List<String> named = Optional.ofNullable(paths).orElse(List.of());
      if (files.size() > ScenarioFileBounds.MOST_FILES) {
         throw new TooManyScenarioFiles(ScenarioFileBounds.MOST_FILES);
      }
      IntStream.range(0, files.size())
            .forEach(rank -> sized(files.get(rank), FeatureUpload.path(files.get(rank), named, rank)));
      return FeatureUpload.documents(files, named);
   }

   /**
    * The one feature document of a check: refused when missing, too large, not
    * UTF-8 text or blank.
    */
   static FeatureDocument document(FileUpload upload, String featurePath) {
      if (upload == null) {
         throw new ScenarioFileMissing();
      }
      String path = FeatureUpload.path(upload, Optional.ofNullable(featurePath).stream().toList(), 0);
      sized(upload, path);
      FeatureUpload.Read read = FeatureUpload.read(List.of(upload), List.of(path));
      if (read.unread() > 0) {
         throw new ScenarioFileNotText(path);
      }
      return read.documents().stream().findFirst().orElseThrow(() -> new ScenarioFileWithoutScenario(path));
   }

   private static void sized(FileUpload upload, String path) {
      if (upload.size() > MOST_BYTES) {
         throw new ScenarioFileTooLong(path, ScenarioFileBounds.LONGEST_FILE);
      }
   }
}
