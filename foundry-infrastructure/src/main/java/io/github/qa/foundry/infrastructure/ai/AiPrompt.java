package io.github.qa.foundry.infrastructure.ai;

import io.github.qa.foundry.application.design.port.AskedField;
import java.util.List;
import java.util.stream.IntStream;

/**
 * What every AI engine is asked (E4.5): Foundry's instructions, then the gaps
 * numbered from 1, each its operation, path, field name and schema, never a
 * value; as many as {@value #LONGEST} characters hold.
 */
final class AiPrompt {
   static final int LONGEST = 32 * 1024;
   static final String INSTRUCTIONS = """
         You fill example values of an API contract for test mocks. Answer with one JSON object and nothing else: \
         each key is the number of a field listed below, each value a realistic, fictitious JSON number, string or \
         boolean that the field's schema accepts. Leave out a field you cannot fill. Never write a real person's \
         data, a secret, a key or a password. The fields:
         """;

   private AiPrompt() {
   }

   static String of(List<AskedField> fields) {
      StringBuilder prompt = new StringBuilder(INSTRUCTIONS);
      IntStream.range(0, fields.size()).mapToObj(index -> line(index + 1, fields.get(index)))
            .takeWhile(line -> prompt.length() + line.length() <= LONGEST).forEach(prompt::append);
      return prompt.toString();
   }

   private static String line(int number, AskedField field) {
      return number + ". " + field.operation() + " " + field.path() + " (" + field.name() + "): " + field.schema()
            + "\n";
   }
}
