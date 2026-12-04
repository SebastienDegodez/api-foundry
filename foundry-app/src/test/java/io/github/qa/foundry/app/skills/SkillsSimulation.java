package io.github.qa.foundry.app.skills;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Comparator;
import java.util.Map;
import java.util.stream.Stream;

/**
 * The team spaces of the team skills tests and the OpenAI-compatible endpoint
 * they use (E4.1, PRD §11 Tests): {@code src/test/resources/skills-team-spaces}
 * copied into {@code target/skills-team-spaces}, where {@code skills-team} is
 * made a git checkout at {@link #FIRST_COMMIT} (its {@code .git} holds only
 * {@code HEAD} and its branch: no git is run); the endpoint is a real Microcks
 * in a container ({@link MicrocksHolder}) serving
 * {@code openai/openai-ai-engine-skills.yaml}, whose answer depends on the
 * skills its prompt holds, enabled for {@value #SPACE} only. No hand-made
 * server, no provider.
 */
public final class SkillsSimulation implements QuarkusTestResourceLifecycleManager {
   public static final String SPACE = "skills-team";
   public static final String SERVICE = "OpenAI-compatible AI engine skills";
   public static final String MODEL = "gpt-4o-mini";
   public static final String FIRST_COMMIT = "0b1c2d3e4f5a69788796a5b4c3d2e1f00a1b2c3d";
   public static final String SECOND_COMMIT = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";
   public static final Path DIRECTORY = Path.of("target/skills-team-spaces");
   private static final Path FIXTURES = Path.of("src/test/resources/skills-team-spaces");

   @Override
   public Map<String, String> start() {
      prepare();
      return Map.of("foundry.team-spaces.directory", DIRECTORY.toAbsolutePath().toString(), "foundry.ai.openai.url",
            url().toString(), "foundry.ai.openai.model", MODEL, "foundry.ai.openai.spaces", SPACE);
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM; Ryuk removes it at exit.
   }

   /**
    * The team spaces as the fixtures give them, skills-team at the first commit.
    */
   public static void prepare() {
      try {
         delete(DIRECTORY);
         copy(FIXTURES, DIRECTORY);
         Path git = Files.createDirectories(DIRECTORY.resolve(SPACE).resolve(".git/refs/heads"));
         Files.writeString(git.getParent().getParent().resolve("HEAD"), "ref: refs/heads/main\n");
         Files.writeString(git.resolve("main"), FIRST_COMMIT + "\n");
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   /**
    * A pull request merged into skills-team: the skill's new text and the branch
    * at the commit that brought it.
    */
   public static void merge(String skill, String text, String commit) {
      try {
         Files.writeString(DIRECTORY.resolve(SPACE).resolve(".foundry/skills").resolve(skill).resolve("SKILL.md"),
               text);
         Files.writeString(DIRECTORY.resolve(SPACE).resolve(".git/refs/heads/main"), commit + "\n");
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   private static URI url() {
      SharedMicrocks microcks = MicrocksHolder.microcks();
      SharedContainers.once("openai-skills-simulation.imported", () -> {
         try {
            microcks.importAsMainArtifact(Path.of("src/test/resources/openai/openai-ai-engine-skills.yaml").toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import the OpenAI skills simulation into Microcks", e);
         }
      });
      // Microcks names the API in the path with « + » between words.
      return URI.create(microcks.getRestMockEndpoint(SERVICE, "1.0.0").replace(" ", "+"));
   }

   private static void copy(Path from, Path to) throws IOException {
      try (Stream<Path> paths = Files.walk(from)) {
         for (Path path : paths.toList()) {
            Path target = to.resolve(from.relativize(path).toString());
            if (Files.isDirectory(path)) {
               Files.createDirectories(target);
            } else {
               Files.copy(path, target);
            }
         }
      }
   }

   private static void delete(Path folder) throws IOException {
      if (!Files.exists(folder)) {
         return;
      }
      try (Stream<Path> paths = Files.walk(folder)) {
         for (Path path : paths.sorted(Comparator.reverseOrder()).toList()) {
            Files.delete(path);
         }
      }
   }
}
