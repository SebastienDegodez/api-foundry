package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.domain.design.CallTarget;
import io.github.qa.foundry.domain.design.DeducedLinks;
import io.github.qa.foundry.domain.design.LocatedAnswer;
import io.github.qa.foundry.domain.design.LocationCall;
import io.github.qa.foundry.domain.design.LocationLinks;
import io.github.qa.foundry.domain.design.ProducerLinks;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.net.URI;
import java.net.URISyntaxException;
import java.util.ArrayDeque;
import java.util.Deque;
import java.util.List;
import java.util.Optional;

/**
 * The links of a workflow other than the contract's (E3.4), for the workflows
 * of scenarios and of journeys alike: those the team declares in its
 * dictionary, and those the domain deduces from the {@code Location} headers of
 * the team space's traffic (at most {@value LocationLinks#MOST_CALLS} exchanges
 * read). Reads only this team space (§11 Isolation).
 */
final class WorkflowLinkSources {
   private static final String LOCATION = "location";

   private final TeamDeclaredLinks teamLinks;
   private final ListObservedExchangesHandler observedExchanges;
   private final LocationLinks locations = new LocationLinks();

   WorkflowLinkSources(RetrieveTeamLinksHandler teamLinks, ListObservedExchangesHandler observedExchanges) {
      this.teamLinks = new TeamDeclaredLinks(teamLinks);
      this.observedExchanges = observedExchanges;
   }

   /** The exchanges the team space keeps, in the order they were kept. */
   List<ObservedExchange> exchanges(TeamSpaceId teamSpaceId) {
      return observedExchanges.handle(new ListObservedExchanges(teamSpaceId));
   }

   /** The links the {@code Location} headers of these exchanges show. */
   DeducedLinks deduced(WorkflowContract contract, List<ObservedExchange> exchanges) {
      return locations.deduce(contract.operations(), calls(exchanges));
   }

   /**
    * The exchanges whose success response carries a {@code Location} on the host
    * it reached, the most recent {@value LocationLinks#MOST_CALLS}, oldest first.
    */
   private static List<LocationCall> calls(List<ObservedExchange> exchanges) {
      Deque<LocationCall> recent = new ArrayDeque<>();
      exchanges.stream().filter(exchange -> exchange.status() / 100 == 2)
            .flatMap(exchange -> located(exchange).stream()).forEach(call -> {
               recent.addLast(call);
               if (recent.size() > LocationLinks.MOST_CALLS) {
                  recent.removeFirst();
               }
            });
      return List.copyOf(recent);
   }

   private static Optional<LocationCall> located(ObservedExchange exchange) {
      return Optional.ofNullable(exchange.responseHeaders().get(LOCATION))
            .filter(location -> onItsHost(location, exchange.host()))
            .map(location -> new LocationCall(new CallTarget(exchange.method(), exchange.path()),
                  new LocatedAnswer(location, exchange.responseBody().orElse(""))));
   }

   /**
    * Whether a {@code Location} names a resource of the host the exchange reached:
    * a path ({@code /orders/ORD-1}), or a network-path reference
    * ({@code //api.shop.test/orders/ORD-1}) or an absolute URL whose host is that
    * one, known, an IPv6 host in brackets included; another API's resource never
    * links two operations of this contract.
    */
   static boolean onItsHost(String location, Optional<String> host) {
      String written = location.strip();
      if (written.startsWith("/") && !written.startsWith("//")) {
         return true;
      }
      try {
         String named = new URI(written).getHost();
         return named != null && host.flatMap(WorkflowLinkSources::hostOf).filter(named::equalsIgnoreCase).isPresent();
      } catch (URISyntaxException unreadable) {
         return false;
      }
   }

   /** The host of the host and port an exchange reached, as a URI writes it. */
   private static Optional<String> hostOf(String reached) {
      try {
         return Optional.ofNullable(new URI("//" + reached).getHost());
      } catch (URISyntaxException unreadable) {
         return Optional.empty();
      }
   }

   /**
    * The links the team declares whose operation and target the contract holds, of
    * origin {@code dictionary}.
    */
   ProducerLinks declared(TeamSpaceId teamSpaceId, WorkflowContract contract) {
      return teamLinks.of(teamSpaceId, contract);
   }
}
