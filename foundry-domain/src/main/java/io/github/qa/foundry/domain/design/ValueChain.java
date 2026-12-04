package io.github.qa.foundry.domain.design;

import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The sources of PRD §9, in rank order, and the path parameter values the
 * examples of one design already took ({@link DispatchKeys}): a path parameter
 * takes a value no other example of its operation took (PRD §5).
 */
final class ValueChain {
   private final List<ValueSource> sources;
   private final DispatchKeys keys;

   private ValueChain(List<ValueSource> sources, DispatchKeys keys) {
      this.sources = sources.stream().sorted(Comparator.comparing(ValueSource::rank)).toList();
      this.keys = keys;
   }

   static ValueChain of(List<ValueSource> sources) {
      return new ValueChain(sources, new DispatchKeys());
   }

   /** The same chain with one more source, placed by its rank. */
   ValueChain with(ValueSource source) {
      return new ValueChain(Stream.concat(sources.stream(), Stream.of(source)).toList(), keys);
   }

   /** The same sources, no path parameter value taken yet: a new design. */
   ValueChain renewed() {
      return new ValueChain(sources, new DispatchKeys());
   }

   /** The same sources and a copy of the values taken: a trial design. */
   ValueChain trial() {
      return new ValueChain(sources, keys.copy());
   }

   /** Takes every path parameter value the trial took. */
   void adopt(ValueChain trial) {
      keys.adopt(trial.keys);
   }

   /** The value a technique set on a field, taken when it is a path parameter. */
   void take(ValueField field, ExampleValue value) {
      if (field.isPathParameter()) {
         keys.take(field, value);
      }
   }

   /**
    * The first value a source gives the field; for a path parameter, the first
    * value its operation's examples did not take yet: the resolved one, then the
    * sources' other values, then a numbered one.
    */
   Optional<ResolvedValue> resolve(ValueField field) {
      Optional<ResolvedValue> first = sources.stream().flatMap(source -> source.valueOf(field).stream()).findFirst();
      if (!field.isPathParameter()) {
         return first;
      }
      return keys.claim(field, first, sources.stream().flatMap(source -> source.alternativesOf(field)));
   }
}
