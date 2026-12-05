package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.design.FeatureDocument;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Turns uploaded {@code .feature} files into feature documents named by their
 * repository path ({@code features/pastry.feature}): the path sent with the
 * file at the same rank, else the file name (a browser sends no directory),
 * else {@code feature-<rank>}. A UTF-8 byte order mark is dropped. An empty
 * file holds no scenario and is left out; a file that cannot be read as UTF-8
 * text is left out and counted ({@link #read}), never an error of the whole
 * request.
 */
public final class FeatureUpload {
   private static final String BYTE_ORDER_MARK = "\uFEFF";
   private FeatureUpload() {
   }

   /** The feature documents read, and how many files could not be read. */
   public record Read(List<FeatureDocument> documents, int unread) {
      public Read {
         documents = List.copyOf(documents);
      }
   }

   public static List<FeatureDocument> documents(List<FileUpload> uploads, List<String> paths) {
      return read(uploads, paths).documents();
   }

   public static Read read(List<FileUpload> uploads, List<String> paths) {
      List<FileUpload> files = uploads == null ? List.of() : uploads;
      List<String> named = paths == null ? List.of() : paths;
      List<Optional<Optional<FeatureDocument>>> read = IntStream.range(0, files.size())
            .mapToObj(index -> document(files.get(index), path(files.get(index), named, index))).toList();
      return new Read(read.stream().flatMap(Optional::stream).flatMap(Optional::stream).toList(),
            (int) read.stream().filter(Optional::isEmpty).count());
   }

   /**
    * The repository path of the file of this rank: the path sent at the same rank,
    * else its file name, else {@code feature-<rank>}.
    */
   public static String path(FileUpload upload, List<String> paths, int index) {
      return Stream.of(index < paths.size() ? paths.get(index) : null, upload.fileName())
            .filter(path -> path != null && !path.isBlank()).findFirst().orElse("feature-" + (index + 1));
   }

   /**
    * The document of a file: empty when the file cannot be read (not UTF-8),
    * holding nothing when the file is blank.
    */
   private static Optional<Optional<FeatureDocument>> document(FileUpload upload, String path) {
      try {
         String content = withoutByteOrderMark(Files.readString(upload.uploadedFile(), StandardCharsets.UTF_8));
         return Optional.of(content.isBlank() ? Optional.empty() : Optional.of(new FeatureDocument(path, content)));
      } catch (IOException unreadable) {
         return Optional.empty();
      }
   }

   private static String withoutByteOrderMark(String content) {
      if (content.startsWith(BYTE_ORDER_MARK)) {
         return content.substring(1);
      }
      return content;
   }
}
