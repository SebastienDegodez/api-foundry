package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.SequencedMap;

/**
 * The scalar values of a designed example, as those of a named example of the
 * contract are read (E3.8): its parameters by name, its success body by JSON
 * pointer, objects followed to a depth of {@value #DEEPEST}, arrays not read.
 */
final class DesignedScalars {
   static final int DEEPEST = 16;

   private DesignedScalars() {
   }

   static NamedExample of(Example example) {
      SequencedMap<String, String> parameters = new LinkedHashMap<>();
      example.request().parameters().forEach((name, value) -> parameters.put(name, value.text()));
      SequencedMap<String, String> body = new LinkedHashMap<>();
      example.response().payload().flatMap(Payload::body).ifPresent(json -> flatten("", json.json(), body, 0));
      return new NamedExample(example.name(), new ExampleScalars(parameters, body));
   }

   private static void flatten(String pointer, String json, SequencedMap<String, String> body, int depth) {
      String text = json.strip();
      if (!text.startsWith("{") && !text.startsWith("[")) {
         body.put(pointer, new ExampleValue(text).text());
         return;
      }
      JsonMembers members = JsonMembers.of(text);
      members.names().stream().filter(quoted -> depth < DEEPEST).map(DesignedScalars::unquoted).forEach(name -> members
            .member(name).ifPresent(value -> flatten(pointer + "/" + escaped(name), value, body, depth + 1)));
   }

   private static String unquoted(String quoted) {
      return quoted.substring(1, quoted.length() - 1).replace("\\\"", "\"").replace("\\\\", "\\");
   }

   private static String escaped(String name) {
      return name.replace("~", "~0").replace("/", "~1");
   }
}
