package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.proposal.query.DeliveryExport;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;

/**
 * How {@code --out} writes the checked files under the output directory: each
 * file at its repository path ({@code files}), or their archive
 * {@code <file-name stem>-examples.zip} ({@code zip}). Every path is checked
 * before the first file is written. Answers what it wrote.
 */
enum OutputFormat {
   FILES {
      @Override
      List<Path> write(DeliveryExport export, Path directory) {
         export.files().forEach(file -> inside(directory, file.path()));
         return export.files().stream()
               .map(file -> save(inside(directory, file.path()), file.content().getBytes(StandardCharsets.UTF_8)))
               .toList();
      }
   },
   ZIP {
      @Override
      List<Path> write(DeliveryExport export, Path directory) {
         Path archive = inside(directory, export.archiveName().value());
         return List.of(save(archive, export.archive()));
      }
   };

   abstract List<Path> write(DeliveryExport export, Path directory);

   private static Path save(Path target, byte[] content) {
      try {
         Files.createDirectories(target.getParent());
         return Files.write(target, content);
      } catch (IOException unwritable) {
         throw new UncheckedIOException(target.toString(), unwritable);
      }
   }

   /** The path under the directory; a path that would leave it is refused. */
   private static Path inside(Path directory, String path) {
      Path root = directory.toAbsolutePath().normalize();
      Path target = root.resolve(path).normalize();
      if (!target.startsWith(root)) {
         throw new UncheckedIOException(new IOException("outside the output directory: " + path));
      }
      return target;
   }
}
