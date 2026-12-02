package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.proposal.api.NoteDraft;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.ScenarioDraft;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ValueTraces;

/**
 * Test design's side of the Anti-Corruption Layer with Proposal and decision:
 * an example as the published review item draft, with its values and their
 * origins (E1.8), its notes, the versioned algorithm that produced it (E1.12)
 * and its scenario (E1.3).
 */
final class ExampleDrafts {
   private ExampleDrafts() {
   }

   static ReviewItemDraft draft(Example example) {
      ValueTraces traces = example.values();
      return new ReviewItemDraft(example.operation(), example.name(), example.technique().text(), example.algorithm(),
            traces.values().stream()
                  .map(trace -> new ValueDraft(trace.path().text(), trace.value().json(), trace.origin().source()))
                  .toList(),
            traces.notes().stream().map(note -> new NoteDraft(note.path().text(), note.reason())).toList(),
            example.scenario().map(trace -> new ScenarioDraft(trace.reference().text(), trace.link().text())));
   }
}
