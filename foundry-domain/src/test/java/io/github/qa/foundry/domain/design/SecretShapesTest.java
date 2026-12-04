package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.junit.jupiter.api.Test;

/**
 * The secret shapes a divergence withholds are those of the delivery checks
 * (E1.10): the contexts share no code, so the expressions are pinned equal,
 * literal by literal, to those of {@code proposal.SecretKind}.
 */
class SecretShapesTest {
   private static final Path DESIGN = source("src/main/java/io/github/qa/foundry/domain/design/SecretShapes.java");
   private static final Path PROPOSAL = source("src/main/java/io/github/qa/foundry/domain/proposal/SecretKind.java");
   private static final Pattern LITERAL = Pattern.compile("\"((?:[^\"\\\\]|\\\\.)*)\"");

   @Test
   void theShapesAreThoseOfTheDeliveryChecks() throws IOException {
      List<String> shapes = expressions(DESIGN);

      assertTrue(shapes.size() >= 12, "the shapes and the placeholder: " + shapes);
      assertEquals(expressions(PROPOSAL), shapes);
   }

   private static Path source(String relative) {
      Path here = Path.of(relative);
      return Files.exists(here) ? here : Path.of("..", "foundry-domain").resolve(relative);
   }

   private static List<String> expressions(Path source) throws IOException {
      Matcher matcher = LITERAL.matcher(Files.readString(source));
      return matcher.results().map(found -> found.group(1))
            .filter(literal -> literal.contains("(?<value>") || literal.startsWith("(?i)<")).toList();
   }
}
