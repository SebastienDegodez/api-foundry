package io.github.qa.foundry.application.design.api;

import java.util.List;

/**
 * Read Model of Test design's open host service (E2.4, PRD §8): the OpenAPI
 * document consolidated from the traffic of one flow, as YAML text; the
 * algorithms that made it; each operation with its calls and the fields
 * {@code schema.inference v1} deduced, required or optional with their counts,
 * a type conflict flagged with each type and its count; the patterns still to
 * confirm, left out of the document (E2.12); the calls of the operations past
 * the limit, left out; what the inference did not read or write, by kind
 * ({@code body}, {@code unreadable}, {@code field}, {@code status},
 * {@code name}, {@code query-name}); how many calls of the flow it read, the
 * cut-off a download reuses.
 */
public record ConsolidatedContract(String flow, List<String> algorithms, List<ConsolidatedOperationView> operations,
      List<PatternToConfirmView> toConfirm, int leftOut, List<UnreadView> unread, int observed, String document) {
   public ConsolidatedContract {
      algorithms = List.copyOf(algorithms);
      operations = List.copyOf(operations);
      toConfirm = List.copyOf(toConfirm);
      unread = List.copyOf(unread);
   }

   /** Whether the document has no operation: no pattern is confirmed yet. */
   public boolean empty() {
      return operations.isEmpty();
   }

   /** One operation of the document: its method, path, calls and fields. */
   public record ConsolidatedOperationView(String method, String path, int calls, List<InferredFieldView> fields) {
      public ConsolidatedOperationView {
         fields = List.copyOf(fields);
      }
   }

   /**
    * One field of an operation: its place ({@code query}, {@code request},
    * {@code response 200}) and path ({@code customer.email}, {@code lines[].sku}),
    * whether it is required, in how many of the enclosing objects it was present,
    * each type it was seen with and how often, whether those types conflict.
    */
   public record InferredFieldView(String place, String path, boolean required, int present, int of,
         List<TypeCountView> types, boolean conflict) {
      public InferredFieldView {
         types = List.copyOf(types);
      }
   }

   /** A type a field was seen with ({@code number}) and how often. */
   public record TypeCountView(String type, int count) {
   }

   /** What the inference did not read or did not write, by kind, and how many. */
   public record UnreadView(String kind, int count) {
   }

   /** A pattern still proposed, its calls left out of the document. */
   public record PatternToConfirmView(String method, String pattern, int calls) {
   }
}
