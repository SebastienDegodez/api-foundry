package io.github.qa.foundry.domain.design;

/**
 * Completes the examples of an existing Arazzo (E3.8, E3.4): at most
 * {@value #MOST_WORKFLOWS} workflows, each step given the first named example
 * of its operation that holds the identifiers the earlier steps' examples
 * propagate to it and the values its criteria ask (reused, never duplicated),
 * else a new example of the technique {@code arazzo} with them set, or flagged
 * when none can be. The workflows share the examples designed: one operation,
 * the same values, one example. Of the source descriptions the document
 * declares, the contract stands for one ({@link ArazzoSources}). Pure and
 * deterministic.
 */
public final class ArazzoExampleDesigner {
   static final int MOST_WORKFLOWS = 20;

   public CompletedWorkflows complete(WrittenWorkflows written, ArazzoContract contract, ValueResolution resolution) {
      DesignedExamples designed = new DesignedExamples(contract.rest(), resolution.renewed());
      designed.reserve(contract.workflow().operations());
      SourcedOperations operations = new SourcedOperations(contract.workflow().operations(),
            ArazzoSources.contractOf(written, contract.workflow()));
      return new CompletedWorkflows(
            written.workflows().stream().limit(MOST_WORKFLOWS)
                  .map(workflow -> new WorkflowCompletion(operations, designed).complete(workflow)).toList(),
            designed.examples());
   }
}
