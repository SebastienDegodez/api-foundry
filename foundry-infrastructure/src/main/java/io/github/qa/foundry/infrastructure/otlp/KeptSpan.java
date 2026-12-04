package io.github.qa.foundry.infrastructure.otlp;

import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
import io.github.qa.foundry.domain.traffic.SpanKind;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * A span being read: its kind and its attributes as text, until the
 * {@code service.name} of its resource is known (E2.4).
 */
record KeptSpan(SpanKind kind, Map<String, String> texts) {
   /**
    * Gives these spans of one resource its {@code service.name}, each span that
    * carries its own keeping it.
    */
   static void serve(List<KeptSpan> spans, Map<String, String> resource) {
      Optional.ofNullable(resource.get(SpanAttributes.SERVICE))
            .ifPresent(service -> spans.forEach(span -> span.texts().putIfAbsent(SpanAttributes.SERVICE, service)));
   }

   /**
    * The attributes of a span with its own trace id, as hexadecimal text, in place
    * of any attribute a sender named {@value SpanAttributes#TRACE} (E2.9).
    */
   static Map<String, String> traced(Map<String, String> texts, Optional<String> trace) {
      texts.remove(SpanAttributes.TRACE);
      trace.ifPresent(hexadecimal -> texts.put(SpanAttributes.TRACE, hexadecimal));
      return texts;
   }

   Span span() {
      return new Span(kind, new SpanAttributes(texts));
   }
}
