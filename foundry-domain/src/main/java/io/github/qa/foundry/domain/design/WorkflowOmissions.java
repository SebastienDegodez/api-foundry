package io.github.qa.foundry.domain.design;

import java.util.List;

/** What was not read, each kind counted once, only when something was left. */
public record WorkflowOmissions(List<WorkflowOmission> omissions) {
   public WorkflowOmissions {
      omissions = omissions.stream().filter(omission -> omission.count() > 0).toList();
   }
}
