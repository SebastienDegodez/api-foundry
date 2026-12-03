package io.github.qa.foundry.cli;

import java.net.URI;
import java.net.URISyntaxException;
import java.nio.file.Path;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.StreamSupport;

/**
 * Where the SARIF report locates the contract file the CLI audits (E1.19): its
 * path relative to the working directory, with forward slashes, the way a
 * pipeline's checkout names it and a code review tool matches it; a
 * {@code file:} URI when the file lies outside the working directory.
 */
final class ArtifactLocation {
   private static final Pattern WINDOWS_DRIVE = Pattern.compile("[A-Za-z]:/.*");

   private ArtifactLocation() {
   }

   static String of(String given, Path workingDirectory) {
      String slashed = given.replace('\\', '/');
      if (WINDOWS_DRIVE.matcher(slashed).matches() && !Path.of(slashed).isAbsolute()) {
         return fileUri("/" + slashed);
      }
      Path directory = workingDirectory.toAbsolutePath().normalize();
      Path file = directory.resolve(slashed).normalize();
      if (file.startsWith(directory)) {
         return StreamSupport.stream(directory.relativize(file).spliterator(), false).map(Path::toString)
               .collect(Collectors.joining("/"));
      }
      return file.toUri().toASCIIString();
   }

   private static String fileUri(String path) {
      try {
         return new URI("file", "", path, null).toASCIIString();
      } catch (URISyntaxException notAPath) {
         throw new IllegalArgumentException("Not a path: " + path, notAPath);
      }
   }
}
