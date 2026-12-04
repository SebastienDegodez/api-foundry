package io.github.qa.foundry.infrastructure.skills;

import io.github.qa.foundry.domain.teamcontext.SkillContent;
import io.github.qa.foundry.domain.teamcontext.SkillHeading;
import java.util.Map;
import java.util.Optional;
import org.yaml.snakeyaml.LoaderOptions;
import org.yaml.snakeyaml.Yaml;
import org.yaml.snakeyaml.constructor.SafeConstructor;

/**
 * The text of a skill or an agent file (E4.1), Markdown opening with a YAML
 * front matter between two {@code ---} lines: its {@code name} and
 * {@code description} when they are texts (any other key ignored: a file brings
 * no tool, flag or setting), and the Markdown after it as instructions. The
 * front matter is at most {@value #LARGEST_FRONT_MATTER} characters, read by
 * SnakeYAML's safe constructor with bounded aliases ({@value #ALIASES}),
 * nesting ({@value #NESTING}) and code points; a file without front matter, or
 * whose front matter is not one mapping, has no content.
 */
final class SkillFileText {
   static final int LARGEST_FRONT_MATTER = 4096;
   static final int ALIASES = 10;
   static final int NESTING = 10;
   private static final String MARKER = "---";

   private SkillFileText() {
   }

   static Optional<SkillContent> content(String file) {
      String text = file.startsWith("﻿") ? file.substring(1) : file;
      String normalised = text.replace("\r\n", "\n");
      if (!normalised.startsWith(MARKER + "\n")) {
         return Optional.empty();
      }
      int end = normalised.indexOf("\n" + MARKER, MARKER.length());
      if (end < 0 || end > LARGEST_FRONT_MATTER) {
         return Optional.empty();
      }
      String body = normalised.substring(end + 1 + MARKER.length());
      if (!body.isEmpty() && body.charAt(0) != '\n') {
         return Optional.empty();
      }
      return frontMatter(normalised.substring(MARKER.length() + 1, end + 1))
            .map(heading -> new SkillContent(heading, body));
   }

   private static Optional<SkillHeading> frontMatter(String yaml) {
      try {
         Object loaded = new Yaml(new SafeConstructor(options())).load(yaml);
         return Optional.ofNullable(loaded).filter(Map.class::isInstance).map(Map.class::cast)
               .map(mapping -> new SkillHeading(text(mapping.get("name")), text(mapping.get("description"))));
      } catch (RuntimeException notYaml) {
         return Optional.empty();
      }
   }

   private static Optional<String> text(Object value) {
      return Optional.ofNullable(value).filter(String.class::isInstance).map(String.class::cast);
   }

   private static LoaderOptions options() {
      LoaderOptions options = new LoaderOptions();
      options.setCodePointLimit(LARGEST_FRONT_MATTER * 2);
      options.setMaxAliasesForCollections(ALIASES);
      options.setNestingDepthLimit(NESTING);
      options.setAllowDuplicateKeys(false);
      return options;
   }
}
