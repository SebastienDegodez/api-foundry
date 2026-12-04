package io.github.qa.foundry.application.feature.contractaudit;

import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.application.contract.query.OwnedAudits;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.contract.command.AuditContracts;
import io.github.qa.foundry.application.contract.command.AuditContractsHandler;
import io.github.qa.foundry.application.contract.query.AuditOverview;
import io.github.qa.foundry.application.contract.query.TeamRulesets;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAuditRuleChoicesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.text.MessageFormat;
import java.util.ArrayList;
import java.util.List;
import java.util.logging.Handler;
import java.util.logging.LogRecord;
import java.util.logging.Logger;
import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * A contract left out of the audit (E1.9, §11 Audit): whatever fails, its
 * origin included, the others are audited; the log names its key, escaped, and
 * why — the refusal's reason or the failure's class —, never what the parser
 * quoted of the contract's content.
 */
class LeftOutContractsTest {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final Logger LOG = Logger.getLogger(AuditContractsHandler.class.getName());

   private final InMemorySources sources = new InMemorySources();
   private final AuditContractsHandler auditContracts = new AuditContractsHandler(
         new ListTeamContractsHandler(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), sources,
               new RetrieveDeclaredContractFilesHandler(sources), new RepositoryDeclaration(sources), sources, sources),
         sources, new TeamRulesets(new RetrieveAuditRuleChoicesHandler(sources)), sources, sources,
         new OwnedAudits(sources, new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
               new RetrieveDeclaredContractFilesHandler(sources),
               new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));
   private final List<String> logged = new ArrayList<>();
   private final Handler capture = new Handler() {
      @Override
      public void publish(LogRecord record) {
         logged.add(MessageFormat.format(record.getMessage(), record.getParameters()));
      }

      @Override
      public void flush() {
         // Nothing buffered.
      }

      @Override
      public void close() {
         // Nothing held.
      }
   };

   @BeforeEach
   void listen() {
      LOG.addHandler(capture);
   }

   @AfterEach
   void stopListening() {
      LOG.removeHandler(capture);
   }

   @Test
   void eachContractLeftOutIsLoggedWithItsKeyAndWhyAndTheOthersAreAudited() {
      sources.importApi(ApiIdentity.of("Order API", "1.3"), "Order API-1.3.yaml", AuditedContracts.ORDER_API,
            AuditedContracts.orderApi());
      sources.importTwice(ApiIdentity.of("Twice API", "1.0"), "Twice\nAPI-1.0.yaml");
      sources.importBroken(ApiIdentity.of("Broken API", "1.0"), "Broken API-1.0.yaml");
      sources.importBroken(ApiIdentity.of("Nameless API", "1.0"), " ");

      AuditOverview overview = auditContracts.handle(new AuditContracts(PAYMENTS_TEAM));

      assertEquals(List.of("microcks:Order API-1.3.yaml"),
            overview.contracts().stream().map(AuditOverview.AuditSummary::key).toList());
      assertEquals(List.of("microcks:Twice\nAPI-1.0.yaml", "microcks:Broken API-1.0.yaml", "microcks: "),
            overview.unreadable());
      assertEquals(List.of("Left the contract microcks:Twice\\u000aAPI-1.0.yaml out of the audit: DUPLICATE_KEY",
            "Left the contract microcks:Broken API-1.0.yaml out of the audit: IllegalStateException",
            "Left the contract microcks:  out of the audit: IllegalArgumentException"), logged);
   }
}
