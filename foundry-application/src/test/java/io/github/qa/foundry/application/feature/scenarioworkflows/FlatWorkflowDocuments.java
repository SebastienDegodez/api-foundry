package io.github.qa.foundry.application.feature.scenarioworkflows;

import io.github.qa.foundry.application.design.port.GeneratedDocumentWriter;
import io.github.qa.foundry.domain.design.DocumentFlag;
import io.github.qa.foundry.domain.design.DocumentMapping;
import io.github.qa.foundry.domain.design.DocumentNode;
import io.github.qa.foundry.domain.design.DocumentNumber;
import io.github.qa.foundry.domain.design.DocumentSequence;
import io.github.qa.foundry.domain.design.DocumentText;
import java.util.ArrayList;
import java.util.List;
import java.util.stream.Collectors;

/**
 * Writes a generated document as one line per scalar, its keys joined by
 * {@code ' > '} and the index of a sequence element in brackets:
 * {@code workflows[0] > steps[2] > stepId: getOrder}. What the scenarios read
 * the document's structure from; the YAML writer is proven by the
 * foundry-infrastructure tests and the walking skeleton.
 */
public final class FlatWorkflowDocuments implements GeneratedDocumentWriter {
   static final String SEPARATOR = " > ";

   @Override
   public String write(DocumentMapping document) {
      List<String> lines = new ArrayList<>();
      flatten("", document, lines);
      return lines.stream().collect(Collectors.joining("\n", "", "\n"));
   }

   private static void flatten(String at, DocumentNode node, List<String> lines) {
      switch (node) {
         case DocumentMapping mapping ->
            mapping.entries().forEach((key, value) -> flatten(at.isEmpty() ? key : at + SEPARATOR + key, value, lines));
         case DocumentSequence sequence -> {
            for (int index = 0; index < sequence.elements().size(); index++) {
               flatten(at + "[" + index + "]", sequence.elements().get(index), lines);
            }
         }
         case DocumentText text -> lines.add(at + ": " + text.value());
         case DocumentNumber number -> lines.add(at + ": " + number.value());
         case DocumentFlag flag -> lines.add(at + ": " + flag.value());
      }
   }
}
