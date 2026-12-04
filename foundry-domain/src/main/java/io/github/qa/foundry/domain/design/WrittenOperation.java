package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Stream;

/**
 * How a written step names its operation (E3.8): its {@code operationId}
 * ({@code createOrder}, or {@code $sourceDescriptions.order-api.createOrder}),
 * or its {@code operationPath}
 * ({@code {$sourceDescriptions.order-api.url}#/paths/~1orders/post}); none for
 * a step that calls a workflow. The source description it names is never
 * fetched: the contract given is the only one read, and a step qualified by
 * another source description names none of its operations
 * ({@link ArazzoSources}).
 */
public record WrittenOperation(Optional<String> identifier, Optional<String> path) {
   private static final String QUALIFIED = "$sourceDescriptions.";
   private static final String PATHS = "#/paths/";
   private static final Pattern SOURCE = Pattern.compile("^\\{?\\$sourceDescriptions\\.([^.}]+)\\.");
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
    * The source description it is qualified by: {@code order-api} of
    * {@code $sourceDescriptions.order-api.createOrder} or of
    * {@code {$sourceDescriptions.order-api.url}#/paths/~1orders/post}.
    */
   Optional<String> source() {
      return Stream.concat(identifier.stream(), path.stream()).map(SOURCE::matcher).filter(Matcher::find)
            .map(found -> found.group(1)).findFirst();
   }

   /**
    * What a flag names: its {@code operationId} when it is a plain name, else
    * nothing; prefixed by its source description when it is not the contract's
    * ({@code payments-api.payOrder}).
    */
   String detail(Optional<String> contract) {
      String operation = identifier.map(WrittenOperation::unqualified).filter(StepGrounding::plain).orElse("");
      return source().filter(StepGrounding::plain).filter(named -> contract.filter(named::equals).isEmpty())
            .map(named -> operation.isEmpty() ? named : named + "." + operation).orElse(operation);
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
