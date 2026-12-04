package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.query.ObservedPathPattern;
import io.github.qa.foundry.application.design.query.PathPatternList;
import io.github.qa.foundry.domain.design.NamedSegment;
import io.github.qa.foundry.domain.design.PathConfirmation;
import io.github.qa.foundry.domain.design.PathCorrection;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import java.util.List;
import java.util.Locale;

/**
 * The path patterns of the caller's team space (E2.8, E2.12; zone 2 of the
 * Sources screen): the algorithm that named them, each pattern with its
 * parameters and where their names come from, its status, its calls and the
 * first paths it holds; how many patterns were not listed; the contract sources
 * that did not answer ({@code microcks}, {@code git}); the journal of the team
 * space's path decisions, most recent first.
 */
public record PathPatternsView(String algorithm, List<Pattern> patterns, int hidden, List<String> unreached,
      List<Decision> decisions) {
   /** One pattern: {@code proposed}, {@code confirmed} or {@code corrected}. */
   public record Pattern(String pattern, String status, int calls, List<String> observed, List<Parameter> parameters) {
   }

   /**
    * One parameter: its name and its origin, {@code contract}, {@code dictionary},
    * {@code previous-segment} or {@code person}, with what tells it.
    */
   public record Parameter(String name, String origin, String detail) {
   }

   /** One decision: {@code confirmed} or {@code corrected}, by whom and when. */
   public record Decision(String decision, String pattern, String corrected, String decider, String decidedAt) {
   }

   static PathPatternsView of(PathPatternList list) {
      return new PathPatternsView(list.algorithm().text(),
            list.patterns().stream().map(PathPatternsView::pattern).toList(), list.hidden(), list.unreached(),
            list.decisions().stream().map(PathPatternsView::decision).toList());
   }

   private static Pattern pattern(ObservedPathPattern observed) {
      return new Pattern(observed.pattern().text(), code(observed.status().name()), observed.calls(),
            observed.observed(), observed.pattern().namedSegments().stream().map(PathPatternsView::parameter).toList());
   }

   private static Parameter parameter(NamedSegment named) {
      return new Parameter(named.name().value(), code(named.origin().source().name()), named.origin().detail());
   }

   private static Decision decision(PathPatternDecided decided) {
      String decider = decided.stamp().decider().name();
      String at = decided.stamp().decidedAt().toString();
      return switch (decided.decision()) {
         case PathConfirmation confirmation ->
            new Decision("confirmed", confirmation.pattern().text(), null, decider, at);
         case PathCorrection correction ->
            new Decision("corrected", correction.proposed().text(), correction.corrected().text(), decider, at);
      };
   }

   private static String code(String name) {
      return name.toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
