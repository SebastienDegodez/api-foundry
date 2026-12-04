package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.design.ScenarioMappings.PatternMapping;
import java.util.List;
import java.util.Optional;

/**
 * The team's step patterns a workflow reads, in file order: at most
 * {@value #MOST}, each at most {@value #LONGEST} characters and
 * {@value #MOST_PARAMETERS} parameters; the others are counted unread.
 */
public record StepPatterns(List<PatternMapping> patterns, int unread) {
   static final int MOST = 200;
   static final int LONGEST = 200;
   static final int MOST_PARAMETERS = 6;

   public StepPatterns {
      patterns = List.copyOf(patterns);
   }

   /** The patterns within bounds, the others counted. */
   public static StepPatterns of(List<PatternMapping> mappings) {
      List<PatternMapping> readable = mappings.stream().limit(MOST).filter(StepPatterns::readable).toList();
      return new StepPatterns(readable, mappings.size() - readable.size());
   }

   private static boolean readable(PatternMapping mapping) {
      return mapping.pattern().expression().length() <= LONGEST
            && mapping.pattern().parameterCount() <= MOST_PARAMETERS;
   }

   /** The first pattern that matches the whole step, its captures with it. */
   PatternMatch match(String step) {
      int abandoned = 0;
      for (PatternMapping mapping : patterns) {
         Optional<MatchedStep> matched = Optional.empty();
         try {
            matched = mapping.pattern().match(new BoundedText(step))
                  .map(captures -> new MatchedStep(mapping.operation(), captures));
         } catch (PatternBudgetSpent spent) {
            abandoned++;
         }
         if (matched.isPresent()) {
            return new PatternMatch(matched, abandoned);
         }
      }
      return new PatternMatch(Optional.empty(), abandoned);
   }
}
