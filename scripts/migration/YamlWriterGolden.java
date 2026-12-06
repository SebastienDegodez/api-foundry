import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ObjectNode;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleExchange;
import io.github.qa.foundry.domain.design.ExampleKey;
import io.github.qa.foundry.domain.design.ExampleLabel;
import io.github.qa.foundry.domain.design.ExampleName;
import io.github.qa.foundry.domain.design.ExampleParameters;
import io.github.qa.foundry.domain.design.ExampleRequest;
import io.github.qa.foundry.domain.design.ExampleResponse;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.Payload;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.infrastructure.yaml.YamlApiExamplesWriter;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Freezes (or checks, with {@code --check}) docs/migration/golden/yaml-writer/cases.json: for each case (the parameters,
 * the body, the status and the media type of one example), the very bytes the Java YamlApiExamplesWriter writes. Run
 * from the repository root, after `mvn package`:
 * java -cp "foundry-infrastructure/target/classes:foundry-application/target/classes:foundry-domain/target/classes:foundry-cli/target/lib/*"
 * scripts/migration/YamlWriterGolden.java [--check] docs/migration/golden/yaml-writer/cases.json
 */
public class YamlWriterGolden {
   public static void main(String[] args) throws Exception {
      boolean check = args[0].equals("--check");
      Path file = Path.of(args[check ? 1 : 0]);
      ObjectMapper mapper = new ObjectMapper();
      JsonNode cases = mapper.readTree(Files.readString(file));
      StringBuilder out = new StringBuilder("[\n");
      int differing = 0;
      for (int index = 0; index < cases.size(); index++) {
         ObjectNode golden = (ObjectNode) cases.get(index);
         String yaml = write(golden);
         differing += yaml.equals(golden.get("yaml").asText()) ? 0 : 1;
         golden.put("yaml", yaml);
         out.append(index == 0 ? "" : ",\n").append(mapper.writeValueAsString(golden));
      }
      out.append("\n]\n");
      if (check) {
         System.out.println(differing + " of " + cases.size() + " differ");
         System.exit(differing == 0 ? 0 : 1);
      }
      Files.writeString(file, out.toString());
   }

   private static String write(JsonNode golden) {
      SequencedMap<String, ExampleValue> parameters = new LinkedHashMap<>();
      golden.get("params").properties()
            .forEach(entry -> parameters.put(entry.getKey(), new ExampleValue(entry.getValue().asText())));
      ExampleValue body = new ExampleValue(golden.get("body").asText());
      Example example = new Example(new ExampleKey(new OperationKey("GET /x"), new ExampleName("nominal")),
            ExampleLabel.of(Technique.NOMINAL),
            new ExampleExchange(new ExampleRequest(new ExampleParameters(parameters), Optional.of(body)),
                  new ExampleResponse(golden.get("status").asText(),
                        Optional.of(new Payload(new MediaType(golden.get("media").asText()), Optional.of(body))))));
      return new YamlApiExamplesWriter().write(ApiIdentity.of("Order API", "1.0"), new ExampleSet(List.of(example)));
   }
}
