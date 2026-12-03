package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.ContractServers;

/** Handles {@link ListServedHosts} (E2.17). */
public final class ListServedHostsHandler {
   private final ListTeamContractsHandler teamContracts;
   private final ContractServers servers;

   public ListServedHostsHandler(ListTeamContractsHandler teamContracts, ContractServers servers) {
      this.teamContracts = teamContracts;
      this.servers = servers;
   }

   public ServedHostNames handle(ListServedHosts query) {
      throw new UnsupportedOperationException("served hosts are not delivered yet");
   }
}
