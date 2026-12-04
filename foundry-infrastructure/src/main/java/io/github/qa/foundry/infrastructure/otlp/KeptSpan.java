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

   Span span() {
      return new Span(kind, new SpanAttributes(texts));
   }
}
