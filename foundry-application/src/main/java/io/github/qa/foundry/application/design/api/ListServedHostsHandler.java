package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.ContractServers;
import io.github.qa.foundry.domain.design.ContractDocument;
import java.util.List;
import java.util.Locale;
import java.util.TreeSet;
import java.util.stream.Collectors;

/**
 * Handles {@link ListServedHosts}: the hosts the servers of every contract of
 * the team space name ({@link ListTeamContractsHandler}), whichever team owns
 * its API, lower-case, sorted, without duplicates (E2.17), and the sources that
 * did not answer. Reads only.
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
      return new ServedHostNames(
            List.copyOf(contracts.contracts().stream().flatMap(
                  contract -> servers.hostsOf(new ContractDocument(contract.artifact(), contract.content())).stream())
                  .map(host -> host.toLowerCase(Locale.ROOT)).collect(Collectors.toCollection(TreeSet::new))),
            contracts.unreached());
   }
}
