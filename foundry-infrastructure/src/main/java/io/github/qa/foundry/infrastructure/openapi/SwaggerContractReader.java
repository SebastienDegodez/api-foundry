package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLMapper;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.swagger.v3.oas.models.OpenAPI;
import io.swagger.v3.oas.models.Operation;
import io.swagger.v3.oas.models.PathItem;
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * Reads an OpenAPI 3.x document with swagger-parser and translates it into the
 * design's own contract model (Anti-Corruption Layer). The root field decides
 * first: only {@code openapi: 3.x} passes; AsyncAPI, Swagger 2.0 and any other
 * document are refused with {@link ContractNotSupported} (E1.11).
 */
public final class SwaggerContractReader implements ContractReader {
   private static final ObjectMapper ROOT_READER = new YAMLMapper();

   @Override
   public RestContract read(ContractDocument document) {
      if (!isOpenApi3(document.content())) {
         throw new ContractNotSupported(document.name());
      }
      ParseOptions options = new ParseOptions();
      options.setResolve(true);
      options.setResolveFully(true);
      OpenAPI api = Optional
            .ofNullable(new OpenAPIV3Parser().readContents(document.content(), null, options).getOpenAPI())
            .orElseThrow(() -> new ContractNotSupported(document.name()));
      return new RestContract(ApiIdentity.of(api.getInfo().getTitle(), api.getInfo().getVersion()),
            new ContractPaths(new ContractOperations(operations(api)), new UnresolvedReferences(List.of())));
   }

   private static boolean isOpenApi3(String content) {
      try {
         JsonNode root = ROOT_READER.readTree(content);
         return root != null && root.path("openapi").asText().startsWith("3.");
      } catch (JacksonException unreadable) {
         return false;
      }
   }

   private static List<ContractOperation> operations(OpenAPI api) {
      Map<String, PathItem> paths = Optional.<Map<String, PathItem>>ofNullable(api.getPaths()).orElse(Map.of());
      return paths.entrySet().stream().flatMap(path -> path.getValue().readOperationsMap().entrySet().stream()
            .map(operation -> operation(path.getKey(), path.getValue(), operation))).toList();
   }

   private static ContractOperation operation(String path, PathItem item,
         Map.Entry<PathItem.HttpMethod, Operation> operation) {
      Operation contractOperation = operation.getValue();
      return new ContractOperation(new OperationKey(operation.getKey().name() + " " + path),
            new OperationSpec(
                  OpenApiSchemas.request(item.getParameters(), contractOperation.getParameters(),
                        contractOperation.getRequestBody()),
                  OpenApiSchemas.responses(contractOperation.getResponses())));
   }
}
