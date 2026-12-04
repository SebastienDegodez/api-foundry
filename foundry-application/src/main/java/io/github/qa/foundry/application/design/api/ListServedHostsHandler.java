package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.ContractServers;
import io.github.qa.foundry.domain.design.ContractDocument;
import java.util.List;
import java.util.Locale;
import java.util.TreeSet;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * Handles {@link ListServedHosts}: the hosts the servers of every contract of
 * the team space name ({@link ListTeamContractsHandler}), whichever team owns
 * its API, lower-case, sorted, without duplicates (E2.17), and the sources that
 * did not answer, and the query parameters those contracts declare as API keys.
 * Reads only.
 */
public final class ListServedHostsHandler {
   private final ListTeamContractsHandler teamContracts;
   private final ContractServers servers;

   public ListServedHostsHandler(ListTeamContractsHandler teamContracts, ContractServers servers) {
      this.teamContracts = teamContracts;
      this.servers = servers;
   }

   public ServedHostNames handle(ListServedHosts query) {
      TeamContracts contracts = teamContracts.handle(new ListTeamContracts(query.teamSpaceId()));
      List<ContractDocument> documents = contracts.contracts().stream()
            .map(contract -> new ContractDocument(contract.artifact(), contract.content())).toList();
      return new ServedHostNames(sorted(documents.stream().flatMap(document -> servers.hostsOf(document).stream())),
            contracts.unreached(),
            sorted(documents.stream().flatMap(document -> servers.queryKeysOf(document).stream())));
   }

   private static List<String> sorted(Stream<String> names) {
      return List.copyOf(names.map(name -> name.strip().toLowerCase(Locale.ROOT)).filter(name -> !name.isEmpty())
            .collect(Collectors.toCollection(TreeSet::new)));
   }
}
