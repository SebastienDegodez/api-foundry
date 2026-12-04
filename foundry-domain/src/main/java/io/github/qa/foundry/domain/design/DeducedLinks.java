package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * The links deduced from the {@code Location} headers the traffic shows, one
 * per operation and target, in the order their first call arrived (E3.4).
 */
public record DeducedLinks(List<DeducedLink> links) {
   public DeducedLinks {
      links = List.copyOf(links);
   }

   /** As links a step may chain, of origin {@code location}. */
   public ProducerLinks asProducerLinks() {
      return new ProducerLinks(links.stream().map(DeducedLink::link).toList());
   }

   /**
    * Those a built workflow chains (E3.7): an input of one of its steps fed
    * through a link of origin {@code location} from the link's operation to its
    * target.
    */
   public List<DeducedLink> chainedIn(List<ScenarioWorkflow> workflows) {
      Set<StepChain> chains = workflows.stream().filter(ScenarioWorkflow::built)
            .flatMap(workflow -> workflow.steps().chains(LinkSource.LOCATION).stream()).collect(Collectors.toSet());
      return links.stream()
            .filter(deduced -> deduced.link().link().link().target().operation()
                  .filter(target -> chains.contains(new StepChain(deduced.link().operation(), target))).isPresent())
            .toList();
   }
}
