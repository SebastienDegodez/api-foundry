package io.github.qa.foundry.app.firstlaunch;

import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Comparator;
import java.util.stream.Stream;

/**
 * The team spaces directory of the first-launch tests, under {@code target}:
 * the first launch writes it, so it is never the one of
 * {@code src/test/resources}. Each test starts with no team folder at all.
 */
final class TeamSpacesDirectory {
   static final Path DIRECTORY = Path.of("target", "first-launch", "team-spaces");

   private TeamSpacesDirectory() {
   }

   /** No team folder: every team space is at its first launch. */
   static void empty() {
      try {
         if (Files.exists(DIRECTORY)) {
            try (Stream<Path> paths = Files.walk(DIRECTORY)) {
               paths.sorted(Comparator.reverseOrder()).forEach(TeamSpacesDirectory::delete);
            }
         }
         Files.createDirectories(DIRECTORY);
      } catch (IOException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }

   /** The text of a file of a team folder. */
   static String read(String teamSpace, String file) {
      try {
         return Files.readString(DIRECTORY.resolve(teamSpace).resolve(".foundry").resolve(file));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static void delete(Path path) {
      try {
         Files.delete(path);
      } catch (IOException undeletable) {
         throw new UncheckedIOException(undeletable);
      }
   }
}
