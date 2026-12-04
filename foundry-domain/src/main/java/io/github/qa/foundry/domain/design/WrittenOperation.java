package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;

/**
 * How a written step names its operation (E3.8): its {@code operationId}
 * ({@code createOrder}, or {@code $sourceDescriptions.order-api.createOrder}),
 * or its {@code operationPath}
 * ({@code {$sourceDescriptions.order-api.url}#/paths/~1orders/post}); none for
 * a step that calls a workflow. The source description it names is never
 * fetched: the contract given is the only one read.
 */
public record WrittenOperation(Optional<String> identifier, Optional<String> path) {
   private static final String QUALIFIED = "$sourceDescriptions.";
   private static final String PATHS = "#/paths/";
   private static final Set<String> METHODS = Set.of("get", "put", "post", "delete", "options", "head", "patch",
         "trace");

   /** The operation of the contract it names, if the contract holds it. */
   Optional<WorkflowOperation> in(WorkflowOperations operations) {
      return identifier.map(WrittenOperation::unqualified)
            .flatMap(named -> operations.operations().stream()
                  .filter(operation -> operation.identifier().filter(named::equals).isPresent()).findFirst())
            .or(() -> path.flatMap(WrittenOperation::key).flatMap(operations::find));
   }

   /**
    * What a flag names: its {@code operationId} when it is a plain name, else
    * nothing.
    */
   String detail() {
      return identifier.map(WrittenOperation::unqualified).filter(StepGrounding::plain).orElse("");
   }

   private static String unqualified(String identifier) {
      return identifier.startsWith(QUALIFIED) ? identifier.substring(identifier.lastIndexOf('.') + 1) : identifier;
   }

   /**
    * The key of the JSON pointer after {@code #/paths/}: {@code ~1orders/post} is
    * {@code POST /orders}; none when the path holds no {@code #/paths/}.
    */
   private static Optional<OperationKey> key(String written) {
      int paths = written.indexOf(PATHS);
      if (paths < 0) {
         return Optional.empty();
      }
      String pointer = written.substring(paths + PATHS.length());
      int method = pointer.lastIndexOf('/');
      String verb = pointer.substring(method + 1);
      String template = pointer.substring(0, Math.max(method, 0)).replace("~1", "/").replace("~0", "~");
      return Optional.of(template).filter(text -> text.startsWith("/") && METHODS.contains(verb))
            .map(text -> new OperationKey(verb.toUpperCase(Locale.ROOT) + " " + text));
   }
}
