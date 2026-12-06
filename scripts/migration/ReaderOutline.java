import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.infrastructure.openapi.SwaggerContractReader;
import java.lang.reflect.Field;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.security.MessageDigest;
import java.util.ArrayList;
import java.util.HexFormat;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;

/**
 * The outline of what the Java contract reader (swagger-parser) reads of each contract, one text per contract:
 * the API, every operation in order with its parameters, request body and responses, every schema as one
 * nested line. The .NET reader prints the same outline (OpenApiOutline in Foundry.UnitTest); the golden
 * docs/migration/golden/openapi-reader/outlines.json is this tool's output over the reference contracts.
 *
 * <pre>
 * java -cp "foundry-infrastructure/target/classes:foundry-application/target/classes:foundry-domain/target/classes:foundry-cli/target/lib/*" \
 *   scripts/migration/ReaderOutline.java --freeze docs/migration/golden/openapi-reader/outlines.json &lt;repo-relative contract&gt;...
 * java ... scripts/migration/ReaderOutline.java --print &lt;contract&gt;
 * java ... scripts/migration/ReaderOutline.java --check docs/migration/golden/openapi-reader/outlines.json
 * </pre>
 */
public class ReaderOutline {
   public static void main(String[] args) throws Exception {
      switch (args[0]) {
         case "--print" -> System.out.print(outline(Files.readString(Path.of(args[1])), Path.of(args[1]).getFileName().toString()));
         case "--freeze" -> freeze(Path.of(args[1]), List.of(args).subList(2, args.length));
         case "--check" -> check(Path.of(args[1]));
         default -> throw new IllegalArgumentException(args[0]);
      }
   }

   private static void freeze(Path golden, List<String> files) throws Exception {
      StringBuilder json = new StringBuilder("{\n");
      boolean first = true;
      for (String file : new java.util.TreeSet<>(files)) {
         String text = outline(Files.readString(Path.of(file)), Path.of(file).getFileName().toString());
         json.append(first ? "" : ",\n").append("  ").append(quote(file)).append(": {\"sha256\": ")
               .append(quote(sha(text))).append(", \"operations\": ").append(text.lines().filter(l -> l.startsWith("OP ")).count())
               .append(", \"outline\": ").append(quote(text)).append("}");
         first = false;
      }
      Files.writeString(golden, json.append("\n}\n").toString());
   }

   private static void check(Path golden) throws Exception {
      String content = Files.readString(golden);
      int differing = 0;
      int total = 0;
      for (var entry : content.lines().filter(l -> l.startsWith("  \"")).toList()) {
         String file = entry.substring(3, entry.indexOf("\": {"));
         String expected = entry.substring(entry.indexOf("\"sha256\": \"") + 11, entry.indexOf("\"", entry.indexOf("\"sha256\": \"") + 11));
         total++;
         String actual = sha(outline(Files.readString(Path.of(file)), Path.of(file).getFileName().toString()));
         if (!actual.equals(expected)) {
            differing++;
            System.out.println("DIFFERS " + file);
         }
      }
      System.out.println(differing + " of " + total + " differ");
      System.exit(differing == 0 ? 0 : 1);
   }

   static String outline(String content, String name) {
      try {
         RestContract contract = new SwaggerContractReader().read(new ContractDocument(name, content));
         StringBuilder out = new StringBuilder();
         Object api = get(contract, "api");
         out.append("API ").append(get(get(api, "name"), "value")).append(" ").append(get(get(api, "version"), "value")).append("\n");
         Object operations = get(get(get(contract, "paths"), "operations"), "operations");
         for (Object operation : (List<?>) operations) {
            out.append("OP ").append(get(get(operation, "operation"), "value")).append("\n");
            Object spec = get(operation, "specification");
            Object request = get(spec, "request");
            Map<?, ?> parameters = (Map<?, ?>) get(get(request, "parameters"), "parameters");
            parameters.forEach((key, schema) -> out.append(" P ").append(key).append(" ").append(schema((Object) schema)).append("\n"));
            out.append(" B ").append(optional(get(request, "body")).map(ReaderOutline::schema).orElse("-")).append("\n");
            Object responses = get(spec, "responses");
            Map<?, ?> headers = (Map<?, ?>) get(get(responses, "headers"), "byStatus");
            for (Object response : (List<?>) get(responses, "responses")) {
               Object contents = get(response, "contents");
               String status = (String) get(response, "status");
               out.append(" R ").append(status).append(" media=")
                     .append(((List<?>) get(contents, "mediaTypes")).stream().map(m -> (String) get(m, "value")).toList())
                     .append(" headers=").append(headers == null ? "?" : sorted(headers.get(status))).append("\n");
               optional(get(contents, "content")).ifPresent(content1 -> {
                  Object body = get(content1, "body");
                  out.append("   C ").append(get(get(content1, "mediaType"), "value")).append(" examples=")
                        .append(((Map<?, ?>) get(get(body, "examples"), "examples")).entrySet().stream()
                              .map(e -> e.getKey() + "=" + get(e.getValue(), "json")).toList())
                        .append(" ").append(optional(get(body, "schema")).map(ReaderOutline::schema).orElse("-")).append("\n");
               });
            }
         }
         return out.toString();
      } catch (ContractNotSupported refused) {
         return "REFUSED\n";
      } catch (RuntimeException failed) {
         return "FAILED " + failed.getClass().getSimpleName() + "\n";
      } catch (StackOverflowError overflow) {
         return "FAILED StackOverflowError\n";
      }
   }

   private static String schema(Object spec) {
      Object declared = get(spec, "declared");
      Object definition = get(spec, "definition");
      Object structure = get(definition, "structure");
      Object type = get(structure, "type");
      Object declaredType = get(type, "declared");
      Object members = get(structure, "members");
      Object constraints = get(definition, "constraints");
      Object range = get(constraints, "range");
      Object bounds = get(range, "bounds");
      Object length = get(get(constraints, "text"), "length");
      Object properties = get(members, "properties");
      List<String> parts = new ArrayList<>();
      parts.add("t=" + get(declaredType, "name"));
      parts.add("nul=" + get(declaredType, "nullable"));
      parts.add("f=" + get(type, "format"));
      parts.add("ex=" + optional(get(declared, "example")).map(e -> (String) get(e, "json")).orElse("-"));
      parts.add("en=" + ((List<?>) get(get(declared, "enumeration"), "values")).stream().map(e -> (String) get(e, "json")).toList());
      parts.add("min=" + bound(get(bounds, "minimum")));
      parts.add("max=" + bound(get(bounds, "maximum")));
      parts.add("mul=" + optional(get(range, "multipleOf")).map(v -> ((java.math.BigDecimal) v).toPlainString()).orElse("-"));
      parts.add("len=" + optional(get(length, "minimum")).map(String::valueOf).orElse("-") + ".."
            + optional(get(length, "maximum")).map(String::valueOf).orElse("-"));
      parts.add("pat=" + optional(get(get(constraints, "text"), "pattern")).orElse("-"));
      parts.add("req=" + sorted(get(properties, "required")));
      Map<?, ?> byName = (Map<?, ?>) get(properties, "byName");
      StringBuilder props = new StringBuilder("{");
      byName.forEach((name, property) -> props.append(props.length() > 1 ? "," : "").append(name).append(":").append(schema(property)));
      parts.add("p=" + props.append("}"));
      parts.add("i=" + optional(get(members, "items")).map(ReaderOutline::schema).orElse("-"));
      return "{" + String.join(" ", parts) + "}";
   }

   private static String sorted(Object names) {
      return names instanceof java.util.Collection<?> collection
            ? collection.stream().map(String::valueOf).distinct().sorted().toList().toString() : String.valueOf(names);
   }

   private static String bound(Object bound) {
      return optional(bound).map(b -> ((java.math.BigDecimal) get(b, "value")).toPlainString() + (Boolean.TRUE.equals(get(b, "exclusive")) ? "x" : "")).orElse("-");
   }

   @SuppressWarnings("unchecked")
   private static Optional<Object> optional(Object value) {
      return value instanceof Optional<?> optional ? (Optional<Object>) optional : Optional.ofNullable(value);
   }

   private static Object get(Object target, String name) {
      try {
         Field field = target.getClass().getDeclaredField(name);
         field.setAccessible(true);
         return field.get(target);
      } catch (ReflectiveOperationException missing) {
         throw new IllegalStateException(target.getClass() + "." + name, missing);
      }
   }

   private static String sha(String text) throws Exception {
      return HexFormat.of().formatHex(MessageDigest.getInstance("SHA-256").digest(text.getBytes(StandardCharsets.UTF_8)));
   }

   private static String quote(String text) {
      StringBuilder out = new StringBuilder("\"");
      for (char c : text.toCharArray()) {
         switch (c) {
            case '"' -> out.append("\\\"");
            case '\\' -> out.append("\\\\");
            case '\n' -> out.append("\\n");
            case '\r' -> out.append("\\r");
            case '\t' -> out.append("\\t");
            default -> out.append(c < 0x20 ? String.format("\\u%04x", (int) c) : String.valueOf(c));
         }
      }
      return out.append('"').toString();
   }
}
