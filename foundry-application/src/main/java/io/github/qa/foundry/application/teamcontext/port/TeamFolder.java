package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.DisabledAlgorithms;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.List;

/**
 * Reads the {@code .foundry/} folder of one team space: its configuration and
 * the names of its dictionaries and their content, and its memory files (PRD
 * §10).
 */
public interface TeamFolder {
   TeamConfiguration configuration(TeamSpaceId teamSpaceId);

   List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId);

   /** The dictionaries of the team space, in file-name order. */
   List<TeamDictionary> readDictionaries(TeamSpaceId teamSpaceId);

   /**
    * The files of {@code .foundry/memory/}, in file-name order, read as YAML
    * dictionaries are (E4.2); refused with {@code MemoryFileNotReadable} for one
    * that cannot be. None for a folder that holds no memory.
    */
   default List<TeamDictionary> readMemory(TeamSpaceId teamSpaceId) {
      return List.of();
   }

   /**
    * The algorithms the team space's {@code config.yaml} switches off, under its
    * key {@code disabledAlgorithms}, a YAML list written in flow or block style
    * (E1.12). Nothing switched off for a folder that holds none, or whose file
    * cannot be read.
    */
   default DisabledAlgorithms disabledAlgorithms(TeamSpaceId teamSpaceId) {
      return DisabledAlgorithms.none();
   }
}
