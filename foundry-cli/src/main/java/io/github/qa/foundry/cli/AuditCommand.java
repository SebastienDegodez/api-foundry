package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.contract.query.AuditContract;
import io.github.qa.foundry.application.contract.query.AuditContractHandler;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.domain.contract.ContractAudit;
import io.github.qa.foundry.domain.contract.ContractOrigin;
import io.github.qa.foundry.domain.contract.Finding;
import io.github.qa.foundry.domain.contract.Findings;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.contract.Ruleset;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.infrastructure.openapi.YamlContractOutlines;
import io.github.qa.foundry.infrastructure.sarif.RuleWording;
import io.github.qa.foundry.infrastructure.sarif.SarifReport;
import java.io.IOException;
import java.io.PrintStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.concurrent.Callable;
import java.util.stream.Collectors;
import picocli.CommandLine.Command;
import picocli.CommandLine.Mixin;
import picocli.CommandLine.Option;

/**
 * {@code foundry audit}: audits a contract with the same rules as the Audit
 * screen, prints each finding with its rule and place, and writes the SARIF
 * report a code review tool reads (E1.9, E1.19, E1.6). Exits {@code 2} when a
 * finding is an error, {@code 0} otherwise. The report is in English: it is an
 * artefact (§11 Langues). It translates options into the use case's input and
 * holds no business rule.
 */
@Command(name = "audit", mixinStandardHelpOptions = true, resourceBundle = "i18n.cli-messages")
final class AuditCommand implements Callable<Integer>, Spoken {
   @Option(names = "--contract", required = true, paramLabel = "<source>", descriptionKey = "option.contract")
   String contract;

   @Option(names = "--sarif", paramLabel = "<file>", descriptionKey = "option.sarif")
   Path sarif;

   @Option(names = {"--language", "--lang"}, paramLabel = "fr|en", descriptionKey = "option.language")
   String language;

   @Mixin
   MicrocksOptions microcks = new MicrocksOptions();

   private final PrintStream output;
   private final Environment environment;

   AuditCommand(PrintStream output, Environment environment) {
      this.output = output;
      this.environment = environment;
   }

   @Override
   public Integer call() {
      MicrocksConnection connection = MicrocksConnection.of(environment, microcks);
      ContractDocument document = ContractSources
            .of(contract, () -> new RetrieveImportedContractHandler(connection.contracts())).read();
      ContractAudit audit = new AuditContractHandler(new YamlContractOutlines(), Ruleset.foundry())
            .handle(new AuditContract(origin(document), document.content()));
      Messages messages = messages();
      print(audit, messages);
      if (sarif != null) {
         write(new SarifReport(new Wording(new Messages(Language.ENGLISH))).write(audit));
         output.println(messages.text("report.written", sarif));
      }
      return audit.report().findings().errors() > 0 ? ExitCode.ERROR_FOUND : ExitCode.VALID;
   }

   @Override
   public Messages messages() {
      return new Messages(environment.language(language));
   }

   /**
    * A file is located by its path relative to the working directory, the way a
    * pipeline's checkout names it, or by its {@code file:} URI outside it.
    */
   private ContractOrigin origin(ContractDocument document) {
      if (contract.startsWith("microcks:")) {
         return new ContractOrigin(SourceKind.MICROCKS, document.name());
      }
      return new ContractOrigin(SourceKind.FILE, ArtifactLocation.of(contract, Path.of("")));
   }

   private void print(ContractAudit audit, Messages messages) {
      Findings findings = audit.report().findings();
      output.println(
            messages.text("audit.heading", audit.contract().api().displayName(), audit.report().ruleset().text()));
      findings.values().forEach(finding -> output.println(line(finding, messages)));
      output.println(messages.text("audit.summary", findings.values().size(), findings.errors(), findings.warnings()));
   }

   private String line(Finding finding, Messages messages) {
      RuleIdentity rule = finding.citation().rule().identity();
      return messages.text("audit.finding", messages.text("audit.level." + finding.level().identifier()), rule.text(),
            places(finding.observation().locations().values()),
            new Wording(messages).message(rule, finding.observation().arguments().values()));
   }

   private static String places(List<Location> locations) {
      return locations.stream().map(location -> location.site().name() + ":" + location.line().number())
            .collect(Collectors.joining(", "));
   }

   private void write(String report) {
      try {
         Files.writeString(sarif, report, StandardCharsets.UTF_8);
      } catch (IOException unwritable) {
         throw new UncheckedIOException(sarif.toString(), unwritable);
      }
   }

   /** The words of the rules, from the CLI's message files (E1.21). */
   private record Wording(Messages messages) implements RuleWording {
      @Override
      public String title(RuleIdentity rule) {
         return messages.text("audit.title." + rule.id());
      }

      @Override
      public String message(RuleIdentity rule, List<String> arguments) {
         return messages.text("audit.rule." + rule.id(), arguments.toArray());
      }

      @Override
      public String explanation(RuleIdentity rule) {
         return messages.text("audit.why." + rule.id());
      }
   }
}
