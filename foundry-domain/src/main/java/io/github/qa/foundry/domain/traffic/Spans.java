package io.github.qa.foundry.domain.traffic;

import java.util.List;

/** The spans of one OTLP export, in the order the sender wrote them. */
public final class Spans {
   private final List<Span> spans;

   public Spans(List<Span> spans) {
      this.spans = List.copyOf(spans);
   }

   /** How many spans the export holds. */
   public SpanCount count() {
      return new SpanCount(spans.size());
   }

   /**
    * What the export gives: one exchange per HTTP server span, its bodies read
    * from the team's body attributes, and the count of every other span, ignored
    * (E2.2, E2.7).
    */
   public Reception receive(BodyAttributes bodies) {
      Exchanges exchanges = new Exchanges(spans.stream().flatMap(span -> span.exchange(bodies).stream()).toList());
      return new Reception(exchanges, new IgnoredSpans(spans.size() - exchanges.count()));
   }
}
