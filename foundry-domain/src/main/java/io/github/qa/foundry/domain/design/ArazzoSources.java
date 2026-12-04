package io.github.qa.foundry.domain.design;

import java.util.Comparator;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Function;
import java.util.stream.Collectors;

/**
 * Which source description of an existing Arazzo the contract given stands for
 * (E3.8): the document's only one, else the one whose qualified steps
 * ({@code $sourceDescriptions.orders.createOrder}, or an {@code operationPath}
 * on {@code {$sourceDescriptions.orders.url}}) the contract resolves most, ties
 * to the one whose {@code url} names the contract's file, then the first
 * declared; none when no step of any resolves and no {@code url} names the
 * file. A step qualified by any other names none of the contract's operations.
 */
final class ArazzoSources {
   private ArazzoSources() {
   }

   static Optional<String> contractOf(WrittenWorkflows written, WorkflowContract contract) {
      List<WrittenSource> sources = written.sources();
      if (sources.size() == 1) {
         return Optional.of(sources.getFirst().name());
      }
      Map<String, Long> resolved = written.workflows().stream().flatMap(workflow -> workflow.steps().stream())
            .map(step -> step.call().operation()).filter(operation -> operation.in(contract.operations()).isPresent())
            .flatMap(operation -> operation.source().stream())
            .collect(Collectors.groupingBy(Function.identity(), Collectors.counting()));
      String file = file(contract.source().location());
      Comparator<WrittenSource> best = Comparator
            .comparing((WrittenSource source) -> resolved.getOrDefault(source.name(), 0L)).reversed()
            .thenComparing(source -> !file(source.url()).equals(file));
      return sources.stream().filter(source -> resolved.containsKey(source.name()) || file(source.url()).equals(file))
            .sorted(best).findFirst().map(WrittenSource::name);
   }

   /**
    * The file a location names: {@code order-api-1.3.yaml} of
    * {@code ../order-api-1.3.yaml?raw}.
    */
   private static String file(String location) {
      String path = location.split("[?#]", 2)[0];
      return path.substring(path.lastIndexOf('/') + 1);
   }
}
