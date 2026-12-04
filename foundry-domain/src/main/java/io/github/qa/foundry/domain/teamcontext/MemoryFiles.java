package io.github.qa.foundry.domain.teamcontext;

import java.util.List;
import java.util.Optional;

/**
 * The files of a team space's {@code .foundry/memory/} (E4.2, PRD §10), in
 * file-name order, each a field and its values as a dictionary holds them: the
 * memory promoted by pull request.
 */
public record MemoryFiles(List<TeamDictionary> files) {
   public MemoryFiles {
      files = List.copyOf(files);
   }

   /** Whether a file of this field already holds this value. */
   public boolean hold(LearnedValue learned) {
      return files.stream().filter(file -> learned.field().isNamed(file.field()))
            .anyMatch(file -> file.values().contains(learned.value().text()));
   }

   /** The first file whose field is this one; none when no file holds it. */
   public Optional<DictionaryName> fileFor(MemoryField field) {
      return files.stream().filter(file -> field.isNamed(file.field())).map(TeamDictionary::name).findFirst();
   }
}
