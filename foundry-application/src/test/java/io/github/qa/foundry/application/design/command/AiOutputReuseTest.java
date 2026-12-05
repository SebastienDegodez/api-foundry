package io.github.qa.foundry.application.design.command;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiOutputs;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.aigapfilling.InMemoryTeamAiChoices;
import io.github.qa.foundry.application.feature.aigapfilling.SimulatedAiEngine;
import io.github.qa.foundry.application.feature.aioutputreuse.ClaimsAiContracts;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamSkillsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.design.WrittenAiOutputs;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiName;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SkillPlace;
import io.github.qa.foundry.domain.teamcontext.SkillReading;
import io.github.qa.foundry.domain.teamcontext.SkillScope;
import io.github.qa.foundry.domain.teamcontext.SkillSource;
import io.github.qa.foundry.domain.teamcontext.SkillVersion;
import java.io.UncheckedIOException;
import java.io.IOException;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.function.Consumer;
import java.util.function.UnaryOperator;
import java.util.logging.Handler;
import java.util.logging.LogRecord;
import java.util.logging.Logger;
import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * What the reuse of the AI outputs does when its store or the journal fails, or
 * when there is nothing to ask (E1.7, §11 Audit): the generation always
 * completes, a failure is logged, and an AI value never comes without its
 * trace. Outcomes of the reuse itself are proven by ai-output-reuse.feature.
 */
class AiOutputReuseTest {
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");
   private static final String PROPOSAL = "ai-output-reuse";

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryTeamAiChoices aiChoices = new InMemoryTeamAiChoices();
   private final SimulatedAiEngine engine = new SimulatedAiEngine();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final List<String> warnings = new ArrayList<>();
   private final Handler logged = new Handler() {
      @Override
      public void publish(LogRecord record) {
         warnings.add(java.text.MessageFormat.format(record.getMessage(), record.getParameters()));
      }

      @Override
      public void flush() {
      }

      @Override
      public void close() {
      }
   };
   private final Logger logger = Logger.getLogger(AiGapFilling.class.getName());
   private List<SkillReading> skills = List.of();

   @BeforeEach
   void allowTheAi() {
      teamFolder.configure(CLAIMS, "4211");
      aiChoices.choose(CLAIMS, new AiProvider("copilot-cli"));
      engine.enable(new AiProvider("copilot-cli"), "gpt-4.1");
      engine.proposes("amount", "120.00");
      engine.proposes("motif", "\"Grêle\"");
      logger.addHandler(logged);
   }

   @AfterEach
   void stopListening() {
      logger.removeHandler(logged);
   }

   @Test
   void aContractWithoutGapAsksNothingAndReadsNoOutput() {
      Store store = new Store(false, false);
      RestContract noGap = new RestContract(ApiIdentity.of("Claims API", "0.9"),
            new ContractPaths(
                  new ContractOperations(List.of(new ContractOperation(new OperationKey("GET /claims"),
                        new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.empty()),
                              new ResponseSpecs(List.of(new ResponseSpec("204", Optional.empty()))))))),
                  new UnresolvedReferences(List.of())));

      generate(noGap, store, new Journal(true));

      assertEquals(List.of(), engine.questions());
      assertEquals(0, store.reads);
      assertEquals(1, new RetrieveProposalHandler(proposals)
            .handle(new RetrieveProposal(new ProposalId(PROPOSAL), CLAIMS)).items().size());
   }

   @Test
   void anUnreadableSkillIsLoggedWithItsFileAndTheAiIsStillAsked() {
      skills = List.of(
            SkillReading.unreadable(new SkillSource(new SkillPlace(SkillScope.TEAM, ".foundry/skills/broken/SKILL.md"),
                  SkillVersion.atCommit("a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4"))));

      generate(ClaimsAiContracts.claims(Optional.empty()), new Store(false, false), new Journal(true));

      assertEquals(1, engine.questions().size());
      assertTrue(warnings.stream().anyMatch(warning -> warning.contains("left out of the generation")
            && warning.contains(".foundry/skills/broken/SKILL.md")), warnings.toString());
   }

   @Test
   void outputsThatCannotBeReadAreAskedAgainWithAWarning() {
      generate(ClaimsAiContracts.claims(Optional.empty()), new Store(true, false), new Journal(true));

      assertEquals(1, engine.questions().size());
      assertEquals("120.00", value(ClaimsAiContracts.DECLARE, "amount").value());
      assertTrue(warnings.stream().anyMatch(warning -> warning.contains("cannot be read")), warnings.toString());
   }

   @Test
   void outputsThatCannotBeKeptLeaveTheGenerationAsItIsWithAWarning() {
      generate(ClaimsAiContracts.claims(Optional.empty()), new Store(false, true), new Journal(true));

      assertEquals("ai copilot-cli gpt-4.1", value(ClaimsAiContracts.DECLARE, "amount").origin());
      assertTrue(warnings.stream().anyMatch(warning -> warning.contains("cannot be kept")), warnings.toString());
   }

   @Test
   void aCallTheJournalCannotKeepBringsNoAiValueAndWritesNoOutput() {
      Store store = new Store(false, false);

      generate(ClaimsAiContracts.claims(Optional.empty()), store, new Journal(false));

      assertTrue(!value(ClaimsAiContracts.DECLARE, "amount").origin().startsWith("ai "));
      assertEquals(0, store.writes);
      assertTrue(warnings.stream().anyMatch(warning -> warning.contains("could not be journaled")),
            warnings.toString());
   }

   private void generate(RestContract contract, AiOutputs store, AiUsageJournal journal) {
      contractReader.prepare(ClaimsAiContracts.document(contract).name(), contract);
      new GenerateExamplesHandler(new RetrieveGenerationSettingsHandler(teamFolder), contractReader,
            (api, examples) -> "", new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()),
            new SeededDrawSource(), new RetrieveAiChoiceHandler(aiChoices), engine, journal,
            new RetrieveTeamSkillsHandler(teamSpace -> skills), store)
            .handle(new GenerateExamples(PROPOSAL, CLAIMS, ClaimsAiContracts.document(contract)));
   }

   private ValueProvenance value(OperationKey operation, String field) {
      String path = "request.body." + field;
      return new RetrieveProposalHandler(proposals).handle(new RetrieveProposal(new ProposalId(PROPOSAL), CLAIMS))
            .items().stream().filter(item -> item.key().operation().equals(operation))
            .flatMap(item -> item.values().stream()).filter(traced -> traced.path().equals(path)).findFirst()
            .orElseThrow();
   }

   /**
    * A store of AI outputs that keeps nothing, and may fail to read or to write.
    */
   private static final class Store implements AiOutputs {
      private final boolean unreadable;
      private final boolean unwritable;
      private int reads;
      private int writes;

      Store(boolean unreadable, boolean unwritable) {
         this.unreadable = unreadable;
         this.unwritable = unwritable;
      }

      @Override
      public WrittenAiOutputs written(TeamSpaceId teamSpaceId, AiProvider provider, ApiName api) {
         reads++;
         if (unreadable) {
            throw new UncheckedIOException(new IOException("ai-outputs cannot be read"));
         }
         return WrittenAiOutputs.none();
      }

      @Override
      public void update(TeamSpaceId teamSpaceId, AiProvider provider, ApiName api,
            UnaryOperator<WrittenAiOutputs> change) {
         writes++;
         if (unwritable) {
            throw new UncheckedIOException(new IOException("ai-outputs cannot be written"));
         }
      }
   }

   /** A journal that keeps every call, or none. */
   private record Journal(boolean keeps) implements AiUsageJournal {
      @Override
      public boolean record(TeamSpaceId teamSpaceId, AiCalled call) {
         return keeps;
      }

      @Override
      public boolean read(TeamSpaceId teamSpaceId, Instant since, Consumer<AiCallEntry> reader) {
         return true;
      }

      @Override
      public List<TeamSpaceId> teamSpaces() {
         return List.of();
      }
   }
}
