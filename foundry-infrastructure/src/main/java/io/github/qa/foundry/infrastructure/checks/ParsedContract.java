package io.github.qa.foundry.infrastructure.checks;

import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.CheckResult;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.swagger.v3.oas.models.OpenAPI;
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import io.swagger.v3.parser.core.models.SwaggerParseResult;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The contract a proposal is designed from, parsed by swagger-parser without
 * resolving remote references: the OpenAPI validity check and the operation
 * keys check of E1.10. Without contract, both fail on {@code ContractMissing}.
 */
record ParsedContract(Optional<SourceContract> source, Optional<SwaggerParseResult> parsed) {
   private static final String NO_CONTRACT = "";

   static ParsedContract of(Optional<SourceContract> source) {
      return new ParsedContract(source, source.map(ParsedContract::parse));
   }

   private static SwaggerParseResult parse(SourceContract contract) {
      ParseOptions options = new ParseOptions();
      options.setResolve(false);
      return new OpenAPIV3Parser().readContents(contract.content().value(), null, options);
   }

   CheckResult validity() {
      return new CheckResult(DeliveryCheck.OPENAPI_VALID, parsed.map(this::parserFindings).orElseGet(this::missing));
   }

   private List<CheckFinding> parserFindings(SwaggerParseResult result) {
      List<String> messages = Optional.ofNullable(result.getMessages()).orElse(List.of());
      Stream<String> unreadable = result.getOpenAPI() == null && messages.isEmpty()
            ? Stream.of("not an OpenAPI document")
            : Stream.empty();
      return Stream.concat(messages.stream(), unreadable)
            .map(message -> new CheckFinding(FindingReason.OPENAPI_INVALID, path(), message)).toList();
   }

   CheckResult operationKeys(List<ApiExamplesFile> files) {
      Optional<OpenAPI> api = parsed.map(SwaggerParseResult::getOpenAPI);
      return new CheckResult(DeliveryCheck.OPERATION_KEYS_CONFORM,
            api.map(declared -> unknownOperations(operations(declared), files)).orElseGet(this::missing));
   }

   private static List<CheckFinding> unknownOperations(Set<String> declared, List<ApiExamplesFile> files) {
      return files.stream().flatMap(file -> file.operationKeys().stream().filter(key -> !declared.contains(key))
            .map(key -> new CheckFinding(FindingReason.UNKNOWN_OPERATION, file.path(), key))).toList();
   }

   private static Set<String> operations(OpenAPI api) {
      return Optional.ofNullable(api.getPaths())
            .map(paths -> paths.entrySet().stream()
                  .flatMap(path -> path.getValue().readOperationsMap().keySet().stream()
                        .map(method -> method.name().toUpperCase(Locale.ROOT) + " " + path.getKey()))
                  .collect(Collectors.toSet()))
            .orElse(Set.of());
   }

   private List<CheckFinding> missing() {
      return List.of(new CheckFinding(FindingReason.CONTRACT_MISSING, path(), NO_CONTRACT));
   }

   private String path() {
      return source.map(contract -> contract.path().value()).orElse(NO_CONTRACT);
   }
}
