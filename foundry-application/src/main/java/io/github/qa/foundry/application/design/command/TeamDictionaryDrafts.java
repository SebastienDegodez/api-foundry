package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.proposal.api.ProposalNoteDraft;
import io.github.qa.foundry.application.teamcontext.api.GenerationSettings;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.design.MemoryFile;
import io.github.qa.foundry.domain.design.PromotedMemory;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.TeamDictionaries;
import io.github.qa.foundry.domain.design.UnusedDictionary;
import io.github.qa.foundry.domain.design.ValueDictionary;
import java.util.List;

/**
 * Test design's side of the Anti-Corruption Layer with Team context for the
 * team's dictionaries (E1.1, story #55): the dictionaries of the generation
 * settings as rank 3 of the value resolution, and a proposal note
 * {@code UnusedDictionary} for each dictionary whose field the contract lacks.
 */
final class TeamDictionaryDrafts {
   private static final String UNUSED_DICTIONARY = "UnusedDictionary";

   private TeamDictionaryDrafts() {
   }

   static TeamDictionaries dictionaries(GenerationSettings settings, DrawSource draws) {
      return new TeamDictionaries(settings.seed(),
            settings.dictionaries().stream()
                  .map(dictionary -> new ValueDictionary(dictionary.name(), dictionary.field(), dictionary.values()))
                  .toList(),
            draws);
   }

   /**
    * The promoted memory files of the generation settings as rank 4 of the value
    * resolution (E4.2).
    */
   static PromotedMemory memory(GenerationSettings settings, DrawSource draws) {
      return new PromotedMemory(settings.seed(),
            settings.memory().stream().map(file -> new MemoryFile(file.name(), file.field(), file.values())).toList(),
            draws);
   }

   static List<ProposalNoteDraft> unusedIn(TeamDictionaries dictionaries, RestContract contract) {
      return dictionaries.unusedIn(contract).stream().map(TeamDictionaryDrafts::unused).toList();
   }

   private static ProposalNoteDraft unused(UnusedDictionary dictionary) {
      return new ProposalNoteDraft(UNUSED_DICTIONARY, List.of(dictionary.file(), dictionary.field()));
   }
}
