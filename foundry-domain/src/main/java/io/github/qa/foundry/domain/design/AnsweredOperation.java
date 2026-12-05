package io.github.qa.foundry.domain.design;

import java.util.Map;
import java.util.Optional;

/**
 * The AI's answers about one operation, as they were written (E1.7): the print
 * of what it was asked, and its answer for each gap it answered, by path. A gap
 * it did not answer has none: it is not asked again until the operation changes
 * or a person asks for the AI again.
 */
public final class AnsweredOperation {
   private final OperationPrint print;
   private final Map<ValuePath, GapAnswer> answers;

   public AnsweredOperation(OperationPrint print, Map<ValuePath, GapAnswer> answers) {
      this.print = print;
      this.answers = Map.copyOf(answers);
   }

   public OperationPrint print() {
      return print;
   }

   /** The answers, by path of their gap. */
   public Map<ValuePath, GapAnswer> answers() {
      return answers;
   }

   Optional<GapAnswer> answerOf(ValueField gap) {
      return Optional.ofNullable(answers.get(gap.path()));
   }
}
