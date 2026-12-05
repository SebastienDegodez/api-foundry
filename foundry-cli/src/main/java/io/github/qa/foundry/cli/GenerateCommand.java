package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.application.proposal.query.ReviewPage;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Technique;
import java.io.PrintStream;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.Callable;
import picocli.CommandLine.Command;
import picocli.CommandLine.Mixin;
import picocli.CommandLine.Option;

/**
 * {@code foundry generate}: generates the examples of a contract with the same
 * use cases as the web page, runs the checks of E1.10, prints the coverage per
 * operation and writes the checked files; its exit code reflects only the
 * validity of the artefacts (E1.6). It translates options into use case inputs
 * and holds no business rule.
 */
@Command(name = "generate", mixinStandardHelpOptions = true, resourceBundle = "i18n.cli-messages")
final class GenerateCommand implements Callable<Integer>, Spoken {
   private static final String DEFAULT_REVIEW_PAGE = "http://localhost:8080/";

   @Option(names = "--contract", required = true, paramLabel = "<source>", descriptionKey = "option.contract")
   String contract;

   @Option(names = "--out", defaultValue = "files", paramLabel = "files|zip", descriptionKey = "option.out")
   OutputFormat out;

   @Option(names = "--output-directory", defaultValue = ".", paramLabel = "<directory>", descriptionKey = "option.output-directory")
   Path outputDirectory;

   @Option(names = "--team-space", defaultValue = ".", paramLabel = "<folder>", descriptionKey = "option.team-space")
   Path teamSpace;

   @Option(names = "--technique", paramLabel = "<code>", descriptionKey = "option.technique")
   List<String> techniques = new ArrayList<>();

   @Option(names = {"--language", "--lang"}, paramLabel = "fr|en", descriptionKey = "option.language")
   String language;

   @Option(names = "--review-page-url", paramLabel = "<url>", descriptionKey = "option.review-page-url")
   String reviewPage;

   @Mixin
   MicrocksOptions microcks = new MicrocksOptions();

   private final ApiExamplesWriter apiExamplesWriter;
   private final PrintStream output;
   private final PrintStream errors;
   private final Environment environment;

   GenerateCommand(ApiExamplesWriter apiExamplesWriter, PrintStream output, PrintStream errors,
         Environment environment) {
      this.apiExamplesWriter = apiExamplesWriter;
      this.output = output;
      this.errors = errors;
      this.environment = environment;
   }

   @Override
   public Integer call() {
      ReviewPage page = new ReviewPage(HttpAddress.of("--review-page-url",
            environment.value(reviewPage, "FOUNDRY_REVIEW_PAGE_URL").orElse(DEFAULT_REVIEW_PAGE)));
      MicrocksConnection connection = MicrocksConnection.of(environment, microcks);
      TeamSpaceFolder folder = TeamSpaceFolder.of(teamSpace);
      List<Technique> selected = techniques.stream().map(Technique::withText).toList();
      ContractDocument document = ContractSources
            .of(contract, () -> new RetrieveImportedContractHandler(connection.contracts())).read();
      PipelineResult result = new Pipeline(folder, apiExamplesWriter, page).run(document, selected);
      PipelineReport report = new PipelineReport(messages(), output, errors);
      report.print(result);
      return result.delivery().export().map(export -> report.written(out.write(export, outputDirectory)))
            .orElseGet(() -> report.failed(result.delivery().verdict()));
   }

   /** The person's language: {@code --language}, else {@code LANG}. */
   @Override
   public Messages messages() {
      return new Messages(environment.language(language));
   }
}
