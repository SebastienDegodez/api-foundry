package io.github.qa.foundry.application.feature.harimport;

import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.ExchangeRequest;
import io.github.qa.foundry.domain.traffic.ExchangeResponse;
import io.github.qa.foundry.domain.traffic.Headers;
import io.github.qa.foundry.domain.traffic.HostName;
import io.github.qa.foundry.domain.traffic.HttpMessage;
import io.github.qa.foundry.domain.traffic.HttpMethod;
import io.github.qa.foundry.domain.traffic.IgnoredEntries;
import io.github.qa.foundry.domain.traffic.MessageBody;
import io.github.qa.foundry.domain.traffic.RecordedCall;
import io.github.qa.foundry.domain.traffic.Recording;
import io.github.qa.foundry.domain.traffic.RequestLine;
import io.github.qa.foundry.domain.traffic.RequestTarget;
import io.github.qa.foundry.domain.traffic.StatusCode;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.TreeMap;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * The calls of a HAR file, as the HAR reader gives them, in business words: a
 * browser session on API Pastry and its CDN, some of its requests or responses
 * carrying a header the scenario names.
 */
record RecordedSession(List<RecordedCall> calls) {
   private static final String ACCEPT = "accept";

   static RecordedSession of(String file, String host, int status, String body, int count) {
      return new RecordedSession(IntStream.range(0, count)
            .mapToObj(index -> call(host, "/pastry/Millefeuille", status, Optional.of(body))).toList());
   }

   RecordedSession withAssets(String host, int count) {
      return new RecordedSession(Stream
            .concat(calls.stream(),
                  IntStream.range(0, count).mapToObj(index -> call(host, "/assets/app.js", 200, Optional.empty())))
            .toList());
   }

   int size() {
      return calls.size();
   }

   Recording recording() {
      return new Recording(calls, new IgnoredEntries(0));
   }

   /** The first calls, their request carrying that header besides its own. */
   RecordedSession withRequestHeader(int count, String name, String value) {
      List<RecordedCall> changed = new ArrayList<>(calls);
      IntStream.range(0, count).forEach(index -> {
         Exchange exchange = changed.get(index).exchange();
         ExchangeRequest request = exchange.request();
         changed.set(index, new RecordedCall(changed.get(index).host(), new Exchange(
               new ExchangeRequest(request.line(), with(request.message(), name, value)), exchange.response())));
      });
      return new RecordedSession(changed);
   }

   /** The first calls, their response carrying that header besides its own. */
   RecordedSession withResponseHeader(int count, String name, String value) {
      List<RecordedCall> changed = new ArrayList<>(calls);
      IntStream.range(0, count).forEach(index -> {
         Exchange exchange = changed.get(index).exchange();
         ExchangeResponse response = exchange.response();
         changed.set(index, new RecordedCall(changed.get(index).host(), new Exchange(exchange.request(),
               new ExchangeResponse(response.status(), with(response.message(), name, value)))));
      });
      return new RecordedSession(changed);
   }

   /** The first calls, their request aimed at that target instead of its own. */
   RecordedSession withTarget(int count, String target) {
      List<RecordedCall> changed = new ArrayList<>(calls);
      String[] pathAndQuery = target.split("\\?", 2);
      RequestTarget requestTarget = new RequestTarget(pathAndQuery[0],
            Optional.of(pathAndQuery).filter(parts -> parts.length == 2).map(parts -> parts[1]));
      IntStream.range(0, count).forEach(index -> {
         Exchange exchange = changed.get(index).exchange();
         ExchangeRequest request = exchange.request();
         changed.set(index,
               new RecordedCall(changed.get(index).host(), new Exchange(
                     new ExchangeRequest(new RequestLine(request.line().method(), requestTarget), request.message()),
                     exchange.response())));
      });
      return new RecordedSession(changed);
   }

   private static HttpMessage with(HttpMessage message, String name, String value) {
      TreeMap<String, String> headers = new TreeMap<>(message.headers().values());
      headers.put(name.toLowerCase(Locale.ROOT), value);
      return new HttpMessage(new Headers(headers), message.body());
   }

   private static RecordedCall call(String host, String path, int status, Optional<String> body) {
      TreeMap<String, String> requestHeaders = new TreeMap<>();
      requestHeaders.put(ACCEPT, "application/json");
      TreeMap<String, String> responseHeaders = new TreeMap<>();
      responseHeaders.put("content-type", "application/json");
      return new RecordedCall(new HostName(host),
            new Exchange(
                  new ExchangeRequest(new RequestLine(new HttpMethod("GET"), new RequestTarget(path, Optional.empty())),
                        new HttpMessage(new Headers(requestHeaders), Optional.empty())),
                  new ExchangeResponse(new StatusCode(status),
                        new HttpMessage(new Headers(responseHeaders), body.map(MessageBody::new)))));
   }
}
