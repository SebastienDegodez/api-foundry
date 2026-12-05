package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Function;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * The AI outputs already written for an API (E1.7, 2nd sentence): « written
 * once and regenerated only on request ». An operation whose gaps are asked as
 * they were ({@link OperationPrint}) takes its written answers again, without
 * asking the AI; only the operations never answered, or changed since, are
 * asked ({@link #unwritten}), and every one when the model or the skills sent
 * changed ({@link AskedWith}). A written answer is untrusted as any other: the
 * design keeps it only when the field's schema accepts it
 * ({@link ValueGaps#filled(List)}).
 */
public final class WrittenAiOutputs {
   private final Map<OperationKey, AnsweredOperation> operations;

   /** These outputs, the last one of an operation kept. */
   public WrittenAiOutputs(List<AnsweredOperation> operations) {
      this.operations = operations.stream().collect(Collectors.toMap(written -> written.print().operation(),
            Function.identity(), (former, later) -> later, LinkedHashMap::new));
   }

   /** No output written yet. */
   public static WrittenAiOutputs none() {
      return new WrittenAiOutputs(List.of());
   }

   /** The written operations. */
   public List<AnsweredOperation> operations() {
      return List.copyOf(operations.values());
   }

   /**
    * The gaps the AI is to be asked about: every gap of each operation not written
    * with the print the design and what the AI is asked with give it now, in their
    * order.
    */
   public List<ValueField> unwritten(List<ValueField> gaps, AskedWith askedWith) {
      return gaps.stream().filter(gap -> written(gap.operation(), gaps, askedWith).isEmpty()).toList();
   }

   /**
    * One answer per gap, in their order: the answer just given for a gap asked
    * (the answers given follow the gaps asked), the written answer for any other.
    */
   public List<Optional<GapAnswer>> answers(List<ValueField> gaps, AskedWith askedWith, List<ValueField> asked,
         List<Optional<GapAnswer>> given) {
      Map<FieldAddress, Optional<GapAnswer>> fresh = fresh(asked, given);
      return gaps.stream()
            .map(gap -> fresh.containsKey(gap.address())
                  ? fresh.get(gap.address())
                  : written(gap.operation(), gaps, askedWith).flatMap(operation -> operation.answerOf(gap)))
            .toList();
   }

   /**
    * These outputs, where each operation asked is written again with the answers
    * just given that its gaps' schemas accept ({@link ProposedValue}), and its
    * print: the next design asking the same with the same model and skills takes
    * them again. A refused answer is not written: its gap stays unanswered until
    * the operation changes or a person asks for the AI again.
    */
   public WrittenAiOutputs with(List<ValueField> asked, AskedWith askedWith, List<Optional<GapAnswer>> given) {
      Map<FieldAddress, Optional<GapAnswer>> fresh = fresh(asked, given);
      Map<OperationKey, AnsweredOperation> next = new LinkedHashMap<>(operations);
      asked.stream().map(ValueField::operation).distinct()
            .forEach(operation -> next.put(operation,
                  new AnsweredOperation(OperationPrint.of(operation, asked, askedWith),
                        asked.stream().filter(gap -> gap.operation().equals(operation))
                              .flatMap(gap -> fresh.get(gap.address()).stream()
                                    .filter(answer -> new ProposedValue(answer.json()).fits(gap))
                                    .map(answer -> Map.entry(gap.path(), answer)))
                              .collect(Collectors.toMap(Map.Entry::getKey, Map.Entry::getValue)))));
      return new WrittenAiOutputs(List.copyOf(next.values()));
   }

   private Optional<AnsweredOperation> written(OperationKey operation, List<ValueField> gaps, AskedWith askedWith) {
      return Optional.ofNullable(operations.get(operation))
            .filter(written -> written.print().equals(OperationPrint.of(operation, gaps, askedWith)));
   }

   private static Map<FieldAddress, Optional<GapAnswer>> fresh(List<ValueField> asked,
         List<Optional<GapAnswer>> given) {
      Map<FieldAddress, Optional<GapAnswer>> fresh = new LinkedHashMap<>();
      IntStream.range(0, asked.size()).forEach(
            index -> fresh.put(asked.get(index).address(), index < given.size() ? given.get(index) : Optional.empty()));
      return fresh;
   }
}
