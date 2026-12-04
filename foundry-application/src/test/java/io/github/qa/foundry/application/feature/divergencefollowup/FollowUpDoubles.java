package io.github.qa.foundry.application.feature.divergencefollowup;

import io.github.qa.foundry.application.design.port.DivergenceDecisionClock;
import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.application.design.port.MicrocksService;
import io.github.qa.foundry.application.design.port.MicrocksServices;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import io.github.qa.foundry.domain.design.ContractUpdateMode;
import io.github.qa.foundry.domain.design.DivergenceDecided;
import io.github.qa.foundry.domain.design.DivergenceHandling;
import io.github.qa.foundry.domain.design.DivergenceMode;
import io.github.qa.foundry.domain.design.DivergenceModes;
import io.github.qa.foundry.domain.design.DivergencePolicy;
import io.github.qa.foundry.domain.design.DivergenceRule;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.design.RuleTreatment;
import io.github.qa.foundry.domain.design.RuleTreatments;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.net.URI;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Predicate;

/**
 * In-memory doubles of the divergence decisions journal and its clock, one
 * minute later at each decision, of the divergence settings of the team
 * folders, of the services Microcks holds, and of the path patterns a person
 * confirmed. The journal file and the {@code config.yaml} reader are proven by
 * the foundry-infrastructure tests, the read of a real Microcks by the
 * foundry-app integration tests.
 */
final class FollowUpDoubles
      implements
         DivergenceDecisionJournal,
         DivergenceDecisionClock,
         TeamDivergenceSettings,
         MicrocksServices,
         PathDecisionJournal {
   static final String MICROCKS = "https://microcks.preprod.local";

   private final Map<TeamSpaceId, List<DivergenceDecided>> journal = new HashMap<>();
   private final Map<TeamSpaceId, DivergenceMode> modes = new HashMap<>();
   private final Map<ApiIdentity, DivergenceMode> apiModes = new HashMap<>();
   private final Map<DivergenceRule, RuleTreatment> treatments = new HashMap<>();
   private final Map<ApiIdentity, String> services = new HashMap<>();
   private final Map<TeamSpaceId, List<PathPatternDecided>> paths = new HashMap<>();
   private ContractUpdateMode update = ContractUpdateMode.DOCUMENTED_ONLY;
   private Instant now = Instant.parse("2026-12-04T10:00:00Z");

   void mode(TeamSpaceId teamSpaceId, DivergenceMode mode) {
      modes.put(teamSpaceId, mode);
   }

   void mode(ApiIdentity api, DivergenceMode mode) {
      apiModes.put(api, mode);
   }

   void treat(DivergenceRule rule, RuleTreatment treatment) {
      treatments.put(rule, treatment);
   }

   void update(ContractUpdateMode mode) {
      update = mode;
   }

   void service(ApiIdentity api, String identifier) {
      services.put(api, identifier);
   }

   void fill(TeamSpaceId teamSpaceId, List<DivergenceDecided> decisions) {
      journal.computeIfAbsent(teamSpaceId, none -> new ArrayList<>()).addAll(decisions);
   }

   List<DivergenceDecided> journal(TeamSpaceId teamSpaceId) {
      return List.copyOf(journal.getOrDefault(teamSpaceId, List.of()));
   }

   @Override
   public boolean record(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit,
         Predicate<List<DivergenceDecided>> admits) {
      boolean kept = admits.test(decisions(teamSpaceId, limit));
      if (kept) {
         journal.computeIfAbsent(teamSpaceId, none -> new ArrayList<>()).add(decided);
      }
      return kept;
   }

   @Override
   public List<DivergenceDecided> decisions(TeamSpaceId teamSpaceId, int limit) {
      return journal(teamSpaceId).stream().limit(limit).toList();
   }

   @Override
   public Instant now() {
      now = now.plusSeconds(60);
      return now;
   }

   @Override
   public DivergenceHandling handlingOf(TeamSpaceId teamSpaceId) {
      return new DivergenceHandling(
            new DivergenceModes(modes.getOrDefault(teamSpaceId, DivergenceMode.ALERT_PULL_REQUEST_ON_DEMAND), apiModes),
            new DivergencePolicy(new RuleTreatments(treatments), update));
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, PathPatternDecided decided) {
      paths.computeIfAbsent(teamSpaceId, none -> new ArrayList<>()).add(decided);
   }

   @Override
   public List<PathPatternDecided> decisions(TeamSpaceId teamSpaceId) {
      return List.copyOf(paths.getOrDefault(teamSpaceId, List.of()));
   }

   @Override
   public Optional<MicrocksService> serviceOf(ApiIdentity api) {
      return Optional.ofNullable(services.get(api)).map(identifier -> new MicrocksService(identifier,
            URI.create(MICROCKS + "/tests/create?service=" + identifier)));
   }
}
