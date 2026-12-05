package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionaries;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ContractPathTemplates;
import io.github.qa.foundry.domain.design.DictionaryEntries;
import io.github.qa.foundry.domain.design.NamingDictionaries;
import io.github.qa.foundry.domain.design.NamingDictionary;
import io.github.qa.foundry.domain.design.ObservedPath;
import io.github.qa.foundry.domain.design.ObservedPaths;
import io.github.qa.foundry.domain.design.PathDecisions;
import io.github.qa.foundry.domain.design.PathNamingV2;
import io.github.qa.foundry.domain.design.PathPatternGroup;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import java.util.List;
import java.util.function.Function;
import io.github.qa.foundry.domain.design.DecidedPattern;

/**
 * The path patterns of a team space (E2.8, E2.12): the paths of the exchanges
 * it keeps ({@code ListObservedExchanges}, Traffic observation) named by
 * {@code path.naming v2} after its contracts ({@code ListTeamContracts}) and
 * its dictionaries ({@code RetrieveTeamDictionaries}, Team context; none when
 * one cannot be read), then the decisions of its journal applied; the first
 * {@value #SHOWN} patterns listed, the others counted. Reads only.
 */
public final class PathPatterns {
   /** The patterns listed at most; the others are counted, not listed. */
   public static final int SHOWN = 500;
   private static final int OBSERVED_SHOWN = 3;

   private final TeamRestContracts contracts;
   private final ListObservedExchangesHandler observedExchanges;
   private final RetrieveTeamDictionariesHandler dictionaries;
   private final PathDecisionJournal journal;

   public PathPatterns(ListTeamContractsHandler teamContracts, ContractReader contractReader,
         ListObservedExchangesHandler observedExchanges, RetrieveTeamDictionariesHandler dictionaries,
         PathDecisionJournal journal) {
      this.contracts = new TeamRestContracts(teamContracts, contractReader);
      this.observedExchanges = observedExchanges;
      this.dictionaries = dictionaries;
      this.journal = journal;
   }

   /**
    * The patterns, in the order the first call of each arrived, and the journal,
    * most recent first.
    */
   public PathPatternList of(TeamSpaceId teamSpaceId) {
      List<PathPatternDecided> decided = journal.decisions(teamSpaceId);
      TeamRestContracts.Read read = contracts.of(teamSpaceId);
      PathNamingV2 naming = naming(teamSpaceId, read);
      PathDecisions decisions = new PathDecisions(decided.stream().map(PathPatternDecided::decision).toList());
      List<PathPatternGroup> groups = paths(teamSpaceId).grouped(naming, decisions);
      return new PathPatternList(PathNamingV2.REFERENCE,
            groups.stream().limit(SHOWN)
                  .map(group -> new ObservedPathPattern(group.decided().pattern(), group.decided().status(),
                        group.calls(), group.observed(OBSERVED_SHOWN)))
                  .toList(),
            Math.max(0, groups.size() - SHOWN), read.unreached(), decided.reversed());
   }

   /**
    * The pattern each path of the team space takes, as the Sources screen shows
    * it: named by {@code path.naming v2}, then the decisions of its journal
    * applied; each distinct path decided once.
    */
   public Function<ObservedPath, DecidedPattern> decided(TeamSpaceId teamSpaceId) {
      PathDecisions decisions = new PathDecisions(
            journal.decisions(teamSpaceId).stream().map(PathPatternDecided::decision).toList());
      return paths(teamSpaceId).decided(naming(teamSpaceId, contracts.of(teamSpaceId)), decisions);
   }

   private PathNamingV2 naming(TeamSpaceId teamSpaceId, TeamRestContracts.Read read) {
      return new PathNamingV2(ContractPathTemplates.of(read.restContracts()), dictionaries(teamSpaceId));
   }

   private ObservedPaths paths(TeamSpaceId teamSpaceId) {
      return new ObservedPaths(observedExchanges.handle(new ListObservedExchanges(teamSpaceId)).stream()
            .map(exchange -> new ObservedPath(exchange.path())).toList());
   }

   private NamingDictionaries dictionaries(TeamSpaceId teamSpaceId) {
      try {
         return new NamingDictionaries(dictionaries.handle(new RetrieveTeamDictionaries(teamSpaceId)).stream()
               .map(dictionary -> new NamingDictionary(dictionary.name(),
                     new DictionaryEntries(dictionary.field(), dictionary.values())))
               .toList());
      } catch (DictionaryNotReadable unreadable) {
         return new NamingDictionaries(List.of());
      }
   }
}
