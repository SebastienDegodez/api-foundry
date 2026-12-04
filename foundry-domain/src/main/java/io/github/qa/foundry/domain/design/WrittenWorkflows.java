package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The workflows an existing Arazzo document writes, in document order, as the
 * {@code ArazzoReader} gateway reads them (E3.8).
 */
public record WrittenWorkflows(List<WrittenWorkflow> workflows) {
   public WrittenWorkflows {
      workflows = List.copyOf(workflows);
   }
}
