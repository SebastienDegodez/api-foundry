package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;

/**
 * What a contract offers a workflow and the links of the other sources (E3.2,
 * E3.4): the team's dictionary and the traffic.
 */
public record LinkedContract(WorkflowContract contract, ProducerLinks added) {
   WorkflowOperations operations() {
      return contract.operations();
   }

   /**
    * The links of that operation in the order a step tries them: the contract's,
    * then the team's, then those deduced from traffic.
    */
   Stream<TracedLink> links(WorkflowOperation producer) {
      return Stream.concat(producer.links().stream().map(link -> new TracedLink(link, LinkSource.CONTRACT)),
            added.of(producer.key()));
   }
}
