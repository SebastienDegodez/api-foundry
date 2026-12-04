package io.github.qa.foundry.application.traffic.api;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.HostName;
import io.github.qa.foundry.domain.traffic.HttpMessage;
import io.github.qa.foundry.domain.traffic.MessageBody;
import io.github.qa.foundry.domain.traffic.RequestLine;
import io.github.qa.foundry.domain.traffic.ServiceName;
import io.github.qa.foundry.domain.traffic.TraceId;
import java.util.List;

/**
 * Handles {@link ListObservedExchanges}: the exchanges of this team space only
 * (§11 Isolation), those its retention still keeps (§11 Données), as plain
 * records: no type of {@code domain.traffic} leaves Traffic observation.
 */
public final class ListObservedExchangesHandler {
   private final ExchangeLog log;
   private final TeamTrafficSettings settings;
   private final TrafficClock clock;

   public ListObservedExchangesHandler(ExchangeLog log, TeamTrafficSettings settings, TrafficClock clock) {
      this.log = log;
      this.settings = settings;
      this.clock = clock;
   }

   public List<ObservedExchange> handle(ListObservedExchanges query) {
      return log.history(query.teamSpaceId())
            .keptSince(settings.settingsOf(query.teamSpaceId()).retention().oldestKept(clock.now())).exchanges()
            .stream().map(ListObservedExchangesHandler::observed).toList();
   }

   private static ObservedExchange observed(Exchange exchange) {
      RequestLine line = exchange.request().line();
      HttpMessage request = exchange.request().message();
      HttpMessage response = exchange.response().message();
      return new ObservedExchange(line.method().value(), line.target().path(), line.target().query(),
            exchange.response().status().value(), request.headers().values(), request.body().map(MessageBody::content),
            response.headers().values(), response.body().map(MessageBody::content),
            exchange.flow().service().map(ServiceName::value), exchange.flow().host().map(HostName::value),
            exchange.trace().map(TraceId::value));
   }
}
