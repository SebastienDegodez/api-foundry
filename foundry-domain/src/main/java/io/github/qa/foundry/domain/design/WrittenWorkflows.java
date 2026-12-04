package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The workflows an existing Arazzo document writes, in document order, as the
 * {@code ArazzoReader} gateway reads them (E3.8), and the source descriptions
 * it declares.
 */
public record WrittenWorkflows(List<WrittenWorkflow> workflows, List<WrittenSource> sources) {
   public WrittenWorkflows {
      workflows = List.copyOf(workflows);
      sources = List.copyOf(sources);
   }

   /** Workflows that name no source description. */
   public WrittenWorkflows(List<WrittenWorkflow> workflows) {
      this(workflows, List.of());
   }
}
