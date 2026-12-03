package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.contract.command.AuditContracts;
import io.github.qa.foundry.application.contract.command.AuditContractsHandler;
import io.github.qa.foundry.application.contract.query.AuditOverview;
import io.github.qa.foundry.application.contract.query.ContractAuditNotFound;
import io.github.qa.foundry.application.contract.query.AuditRuleList;
import io.github.qa.foundry.application.contract.query.ListAuditRules;
import io.github.qa.foundry.application.contract.query.ListAuditRulesHandler;
import io.github.qa.foundry.application.contract.query.ListContractAudits;
import io.github.qa.foundry.application.contract.query.ListContractAuditsHandler;
import io.github.qa.foundry.application.contract.query.RetrieveContractAudit;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.teamcontext.api.AuditRulesNotReadable;
import io.github.qa.foundry.domain.contract.AuditRulesInvalid;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.infrastructure.sarif.SarifReport;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.QueryParam;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The contract audit of the caller's team space (E1.9, E1.19): run it on every
 * contract Foundry finds in Microcks and in the team's repository, list the
 * audited contracts, read the findings of one, download them as SARIF. The
 * SARIF report is in English whatever the person's language: it is an artefact
 * (§11 Langues). Translates the request into the use cases' inputs; the rules
 * live in Contract governance.
 */
@Path("/api/audits")
@Produces(MediaType.APPLICATION_JSON)
public class AuditResource {
   static final String SARIF_TYPE = "application/sarif+json";

   private final AuditContractsHandler auditContracts;
   private final ListContractAuditsHandler listContractAudits;
   private final RetrieveContractAuditHandler retrieveContractAudit;
   private final ListAuditRulesHandler listAuditRules;
   private final CallerTeamSpace caller;

   public AuditResource(AuditContractsHandler auditContracts, ListContractAuditsHandler listContractAudits,
         RetrieveContractAuditHandler retrieveContractAudit, ListAuditRulesHandler listAuditRules,
         CallerTeamSpace caller) {
      this.listAuditRules = listAuditRules;
      this.auditContracts = auditContracts;
      this.listContractAudits = listContractAudits;
      this.retrieveContractAudit = retrieveContractAudit;
      this.caller = caller;
   }

   @GET
   public AuditOverview list() {
      return listContractAudits.handle(new ListContractAudits(caller.teamSpaceId()));
   }

   @POST
   public AuditOverview audit() {
      return auditContracts.handle(new AuditContracts(caller.teamSpaceId()));
   }

   /**
    * The rules of the caller's team ruleset, each with its setting (E1.18): zone 2
    * of the Context screen.
    */
   @GET
   @Path("rules")
   public AuditRuleList rules() {
      return listAuditRules.handle(new ListAuditRules(caller.teamSpaceId()));
   }

   @GET
   @Path("findings")
   public ContractAuditView findings(@QueryParam("contract") String contract) {
      return ContractAuditView.of(audited(contract));
   }

   @GET
   @Path("sarif")
   @Produces(SARIF_TYPE)
   public RestResponse<String> sarif(@QueryParam("contract") String contract) {
      ContractAudited audited = audited(contract);
      String report = new SarifReport(new MessagesRuleWording(Language.ENGLISH)).write(audited.audit());
      return RestResponse.ResponseBuilder.ok(report, SARIF_TYPE)
            .header("Content-Disposition", "attachment; filename=\"" + fileName(audited) + "\"").build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractAuditNotFound(ContractAuditNotFound refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(404)
            .entity(Messages.refusal(headers, "ContractAuditNotFound", refusal.contract()))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> auditRulesInvalid(AuditRulesInvalid refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(422)
            .entity(Messages.refusal(headers, "AuditRulesInvalid", refusal.entry()))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> auditRulesNotReadable(AuditRulesNotReadable refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(422)
            .entity(Messages.refusal(headers, "AuditRulesNotReadable")).type(MediaType.APPLICATION_JSON_TYPE).build();
   }

   private ContractAudited audited(String contract) {
      return retrieveContractAudit.handle(new RetrieveContractAudit(caller.teamSpaceId(), String.valueOf(contract)));
   }

   /**
    * {@code order-api-1.3.sarif}: the API's name and version, in lower case,
    * dashed.
    */
   static String fileName(ContractAudited audited) {
      String api = audited.audit().contract().api().displayName();
      return api.toLowerCase(java.util.Locale.ROOT).replaceAll("[^a-z0-9.]+", "-").replaceAll("^-|-$", "") + ".sarif";
   }
}
