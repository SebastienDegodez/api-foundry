package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.List;
import java.util.stream.IntStream;

/**
 * Where a fact of a contract's shape sits (E1.14): the operation
 * ({@code POST /orders}), then {@code request} or the response status
 * ({@code 201}), then the place and name of a parameter ({@code query},
 * {@code limit}) or {@code body} and the names of the properties, {@code []}
 * for the items of an array.
 */
public record FactPlace(List<String> segments) {
   private static final String REQUEST = "request";

   public FactPlace {
      segments = List.copyOf(segments);
   }

   /** The place of an operation. */
   public static FactPlace of(OperationKey operation) {
      return new FactPlace(List.of(operation.value()));
   }

   /** The request of this operation's place. */
   public FactPlace request() {
      return then(REQUEST);
   }

   /** The response of this status, of this operation's place. */
   public FactPlace response(String status) {
      return then(status);
   }

   /** The place one segment under this one. */
   public FactPlace then(String segment) {
      List<String> longer = new ArrayList<>(segments);
      longer.add(segment);
      return new FactPlace(longer);
   }

   /** Whether this place is the other or starts it. */
   public boolean encloses(FactPlace other) {
      return other.segments.size() >= segments.size() && other.segments.subList(0, segments.size()).equals(segments);
   }

   /**
    * A response from its status on; a request otherwise, the operation itself
    * included.
    */
   public MessageFlow flow() {
      if (segments.size() < 2 || segments.get(1).equals(REQUEST)) {
         return MessageFlow.REQUEST;
      }
      return MessageFlow.RESPONSE;
   }

   /** This place and every place that starts it, the shortest first. */
   public List<FactPlace> enclosing() {
      return IntStream.rangeClosed(1, segments.size()).mapToObj(length -> new FactPlace(segments.subList(0, length)))
            .toList();
   }

   /**
    * The place this one is directly under; the operation's own place for itself.
    */
   public FactPlace parent() {
      return new FactPlace(segments.subList(0, Math.max(1, segments.size() - 1)));
   }

   /** This place, under {@code from}, moved under {@code to}. */
   public FactPlace relocated(FactPlace from, FactPlace to) {
      List<String> moved = new ArrayList<>(to.segments);
      moved.addAll(segments.subList(from.segments.size(), segments.size()));
      return new FactPlace(moved);
   }

   /**
    * The place of an alternative of {@code oneOf} or {@code anyOf} under this one:
    * a marker segment ({@code [oneOf]}), then its name, as {@code []} marks the
    * items of an array.
    */
   public FactPlace alternative(String keyword, String name) {
      return then("[" + keyword + "]").then(name);
   }

   /** The place of the schema whose alternative this place is. */
   public FactPlace offering() {
      return parent().parent();
   }

   /** The operation, written {@code VERB /path}. */
   public String operation() {
      return segments.getFirst();
   }

   /** {@code request}, the response status, or empty for the operation itself. */
   public String part() {
      return segments.stream().skip(1).findFirst().orElse("");
   }

   /** The segments under the part: the parameter or the body's properties. */
   public List<String> location() {
      return segments.stream().skip(2).toList();
   }
}
