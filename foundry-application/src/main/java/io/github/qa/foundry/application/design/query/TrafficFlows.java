package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.application.teamcontext.api.MappedFlows.MappedFlow;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.domain.design.ApiCorrespondences;
import io.github.qa.foundry.domain.design.BindingRule;
import io.github.qa.foundry.domain.design.Correspondence;
import io.github.qa.foundry.domain.design.CorrespondenceTable;
import io.github.qa.foundry.domain.design.Correspondences;
import io.github.qa.foundry.domain.design.FlowBinding;
import io.github.qa.foundry.domain.design.FlowName;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The correspondences a team space binds its flows by (E2.4, §14): each
 * contract it owns or shares (§11 Isolation, API ownership rule), read through
 * {@code ListTeamContracts}, an API in both sources being one API, with its
 * name, its Microcks label {@value #LABEL} and the lines of its
 * {@code .foundry/mappings.yaml} that name it by its name and version. Another
 * team's API is never a correspondence. A label or a mapping value longer than
 * {@value #LONGEST} characters names nothing; while Microcks does not answer,
 * no label binds. Reads only.
 */
public final class TrafficFlows {
   static final String LABEL = "foundry-service-name";
   static final int LONGEST = 255;
   private static final String LABEL_PREFIX = LABEL + "=";

   private final TeamRestContracts contracts;
   private final MicrocksContracts microcks;
   private final RetrieveTrafficMappingsHandler mappings;

   public TrafficFlows(ListTeamContractsHandler teamContracts, ContractReader contractReader,
         MicrocksContracts microcks, RetrieveTrafficMappingsHandler mappings) {
      this.contracts = new TeamRestContracts(teamContracts, contractReader);
      this.microcks = microcks;
      this.mappings = mappings;
   }

   /** The contracts of the team space, read, git first. */
   TeamRestContracts.Read contracts(TeamSpaceId teamSpaceId) {
      return contracts.of(teamSpaceId);
   }

   /**
    * The table its flows are bound by: the APIs of these contracts its team owns
    * or shares, in their order, each with its correspondences.
    */
   CorrespondenceTable table(TeamSpaceId teamSpaceId, TeamRestContracts.Read read) {
      Map<ApiIdentity, List<String>> labels = labels();
      List<MappedFlow> mapped = mappings.handle(new RetrieveTrafficMappings(teamSpaceId)).flows();
      return new CorrespondenceTable(read.contracts().stream().filter(contract -> contract.owner().admits(teamSpaceId))
            .map(contract -> contract.contract().api()).distinct()
            .map(api -> new ApiCorrespondences(api, correspondences(api, labels, mapped))).toList());
   }

   /**
    * The API one of the team's own or common contracts a rule binds that flow to,
    * none when it is unmatched (E2.4).
    */
   public Optional<ApiIdentity> bindingOf(TeamSpaceId teamSpaceId, FlowName flow) {
      return table(teamSpaceId, contracts(teamSpaceId)).bind(flow).map(FlowBinding::api);
   }

   /**
    * The lines of the team's {@code .foundry/mappings.yaml} that name an API the
    * table does not hold (another team's, or none Foundry knows), by the key of
    * their service: the API as the line writes it, {@code Shop API 1.0}. They bind
    * nothing; the unmatched flow says so.
    */
   Map<String, String> unknownApis(TeamSpaceId teamSpaceId, CorrespondenceTable table) {
      Set<String> known = table.stream().map(api -> api.api().name().value() + " " + api.api().version().value())
            .collect(Collectors.toSet());
      return mappings.handle(new RetrieveTrafficMappings(teamSpaceId)).flows().stream()
            .filter(flow -> names(flow.service()))
            .filter(flow -> !known.contains(flow.apiName().strip() + " " + flow.apiVersion().strip()))
            .collect(Collectors.toMap(flow -> new FlowName(flow.service()).key(),
                  flow -> flow.apiName().strip() + " " + flow.apiVersion().strip(), (first, second) -> first));
   }

   private static Correspondences correspondences(ApiIdentity api, Map<ApiIdentity, List<String>> labels,
         List<MappedFlow> mapped) {
      Stream<Correspondence> byName = Stream.of(correspondence(BindingRule.SERVICE_NAME, api.name().value()));
      Stream<Correspondence> byLabel = labels.getOrDefault(api, List.of()).stream()
            .filter(label -> label.startsWith(LABEL_PREFIX)).map(label -> label.substring(LABEL_PREFIX.length()))
            .filter(TrafficFlows::names).map(value -> correspondence(BindingRule.MICROCKS_LABEL, value));
      Stream<Correspondence> byMapping = mapped.stream()
            .filter(flow -> flow.apiName().strip().equals(api.name().value())
                  && flow.apiVersion().strip().equals(api.version().value()))
            .map(MappedFlow::service).filter(TrafficFlows::names)
            .map(service -> correspondence(BindingRule.TEAM_MAPPING, service));
      return new Correspondences(Stream.of(byName, byLabel, byMapping).flatMap(stream -> stream).distinct().toList());
   }

   private static Correspondence correspondence(BindingRule rule, String name) {
      return new Correspondence(rule, new FlowName(name.strip()));
   }

   /**
    * Whether that value names a flow: not blank, at most {@value #LONGEST}
    * characters.
    */
   private static boolean names(String value) {
      return !value.isBlank() && value.length() <= LONGEST;
   }

   /** The Microcks labels of each API; none while Microcks does not answer. */
   private Map<ApiIdentity, List<String>> labels() {
      try {
         return microcks.importedApis().stream()
               .collect(Collectors.toMap(ImportedApi::api, ImportedApi::labels, (first, second) -> first));
      } catch (MicrocksUnavailable unavailable) {
         return Map.of();
      }
   }
}
