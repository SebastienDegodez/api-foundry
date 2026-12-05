package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.application.contract.api.ContractNoLongerFound;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.design.port.RepositoryContractNotFound;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.ForgeRulesRefused;
import io.github.qa.foundry.application.proposal.port.PullRequestRefused;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.PullRequestBranchExists;
import io.github.qa.foundry.application.proposal.port.TeamFolderOutdated;
import io.github.qa.foundry.application.teamcontext.port.TeamMemoryFull;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;

import io.github.qa.foundry.domain.proposal.CorrectedPathNotWritable;
import io.github.qa.foundry.domain.proposal.CorrectedValueNotTraced;
import io.github.qa.foundry.domain.proposal.CorrectedValueOutOfContract;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.proposal.PullRequestDescriptionFrozen;
import io.github.qa.foundry.domain.proposal.PullRequestTitleMissing;
import io.github.qa.foundry.domain.proposal.PullRequestTitleInvalid;
import io.github.qa.foundry.domain.proposal.PullRequestBodyTooLong;
import io.github.qa.foundry.app.proposal.PreviewDigestMissing;
import io.github.qa.foundry.app.proposal.PullRequestTextMissing;
import io.github.qa.foundry.app.proposal.ConformanceView;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.ApiOwnedByAnotherTeam;
import io.github.qa.foundry.domain.shared.ApiOwnerUnknown;
import io.github.qa.foundry.domain.shared.RepositoryOwnedByAnotherTeam;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.stream.Collectors;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.query.ScenarioFileTooLong;
import io.github.qa.foundry.application.design.query.ScenarioFileWithoutScenario;
import io.github.qa.foundry.application.design.query.TooManyScenarioFiles;
import io.github.qa.foundry.app.proposal.ScenarioFileMissing;
import io.github.qa.foundry.app.proposal.ScenarioFileNotText;
import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.design.ContractWithoutOperation;
import io.github.qa.foundry.domain.design.DuplicateOperation;
import io.github.qa.foundry.domain.design.TechniqueNotSupported;
import io.github.qa.foundry.domain.proposal.ApprovalRefused;
import io.github.qa.foundry.domain.proposal.ArchiveUnavailable;
import io.github.qa.foundry.domain.proposal.ProposalAlreadyApproved;
import io.github.qa.foundry.domain.proposal.ProposalChangedMeanwhile;
import io.github.qa.foundry.domain.proposal.AutomaticAcceptanceNotFound;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ReviewItemNotFound;
import io.github.qa.foundry.domain.shared.ExamplesModeNotSupported;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.ConfidenceThresholdInvalid;
import io.github.qa.foundry.domain.teamcontext.DictionaryLineEmpty;
import io.github.qa.foundry.domain.teamcontext.ConfigurationNotFound;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotFound;
import io.github.qa.foundry.domain.teamcontext.LearnedValueNotFound;
import io.github.qa.foundry.domain.teamcontext.MemoryFileNotReadable;
import io.github.qa.foundry.domain.design.ObservedValueNotFound;
import io.github.qa.foundry.domain.proposal.TeamFolderUnchanged;
import io.github.qa.foundry.domain.teamcontext.PrLanguageNotSupported;
import io.github.qa.foundry.domain.teamcontext.RetentionDays;
import io.github.qa.foundry.domain.teamcontext.RetentionDaysInvalid;
import io.github.qa.foundry.domain.teamcontext.SettingNotEditable;
import io.github.qa.foundry.domain.teamcontext.ConfigurationNotEditable;
import io.github.qa.foundry.domain.teamcontext.SeedMissing;
import io.github.qa.foundry.domain.shared.ContractFilePatternInvalid;
import io.github.qa.foundry.domain.shared.RepositoryNotReached;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannelNotSupported;
import io.github.qa.foundry.domain.teamcontext.MicrocksAddressInvalid;
import io.github.qa.foundry.domain.teamcontext.TeamSpaceConfiguredInRepository;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/** Translates the refusals of the core into HTTP answers with their message. */
public class RefusalMappers {

   /**
    * A contract its source no longer holds, read by an audit correction or a
    * contract update (E1.15, E2.13), whichever resource asked.
    */
   @ServerExceptionMapper
   public RestResponse<Refusal> contractNoLongerFound(ContractNoLongerFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ContractNoLongerFound", refusal.contract()));
   }

   /** A contract the minimal patch cannot read (E1.15, E2.13). */
   @ServerExceptionMapper
   public RestResponse<Refusal> contractNotReadable(ContractNotReadable refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ContractNotReadable"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractNotSupported(ContractNotSupported refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ContractNotSupported"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractWithoutOperation(ContractWithoutOperation refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ContractWithoutOperation"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> duplicateOperation(DuplicateOperation refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "DuplicateOperation", refusal.operation().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> microcksUnavailable(MicrocksUnavailable refusal, HttpHeaders headers) {
      return answer(503, Messages.refusal(headers, "MicrocksUnavailable"));
   }

   /**
    * A change to another team's API (API ownership rule): named with its API and
    * the team spaces it belongs to, so that the person knows whom to ask.
    */
   @ServerExceptionMapper
   public RestResponse<Refusal> apiOwnedByAnotherTeam(ApiOwnedByAnotherTeam refusal, HttpHeaders headers) {
      return answer(403, Messages.refusal(headers, "ApiOwnedByAnotherTeam", refusal.api().displayName(),
            refusal.owner().teams().stream().map(TeamSpaceId::value).collect(Collectors.joining(", "))));
   }

   /**
    * A change to an API whose owner Foundry cannot tell (API ownership rule, fail
    * closed): named with its API; reading it stays open.
    */
   @ServerExceptionMapper
   public RestResponse<Refusal> apiOwnerUnknown(ApiOwnerUnknown refusal, HttpHeaders headers) {
      return answer(403, Messages.refusal(headers, "ApiOwnerUnknown", refusal.api().displayName()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> repositoryOwnedByAnotherTeam(RepositoryOwnedByAnotherTeam refusal,
         HttpHeaders headers) {
      return answer(403, Messages.refusal(headers, "RepositoryOwnedByAnotherTeam", refusal.repository().value(),
            refusal.owner().teams().stream().map(TeamSpaceId::value).collect(Collectors.joining(", "))));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> importedApiNotFound(ImportedApiNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ImportedApiNotFound", refusal.api().displayName()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> repositoryLocationInvalid(RepositoryLocationInvalid refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "RepositoryLocationInvalid", refusal.text()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> repositoryContractNotFound(RepositoryContractNotFound refusal, HttpHeaders headers) {
      ContractLocation location = refusal.location();
      return answer(404, Messages.refusal(headers, "RepositoryContractNotFound", location.path().value(),
            location.branch().branch().value(), location.branch().repository().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> repositoryUnavailable(RepositoryUnavailable refusal, HttpHeaders headers) {
      return answer(503, Messages.refusal(headers, "RepositoryUnavailable", refusal.forge().displayName()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> forgePermissionMissing(ForgePermissionMissing refusal, HttpHeaders headers) {
      return answer(403, Messages.refusal(headers, "ForgePermissionMissing", refusal.permission()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> forgeRepositoryNotFound(ForgeRepositoryNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ForgeRepositoryNotFound", refusal.base().repository().value(),
            refusal.base().branch().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pullRequestBranchExists(PullRequestBranchExists refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "PullRequestBranchExists", refusal.branch().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> forgeUnavailable(ForgeUnavailable refusal, HttpHeaders headers) {
      return answer(503, Messages.refusal(headers, "ForgeUnavailable", refusal.forge().displayName()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> forgeRulesRefused(ForgeRulesRefused refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "ForgeRulesRefused", refusal.branch().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pullRequestRefused(PullRequestRefused refusal, HttpHeaders headers) {
      return answer(409,
            Messages.refusal(headers, "PullRequestRefused", refusal.forge().displayName(), refusal.branch().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> techniqueNotSupported(TechniqueNotSupported refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "TechniqueNotSupported", refusal.technique()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> approvalRefused(ApprovalRefused refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "ApprovalRefused", refusal.pendingCount()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> archiveUnavailable(ArchiveUnavailable refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "ArchiveUnavailable"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> proposalAlreadyApproved(ProposalAlreadyApproved refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "ProposalAlreadyApproved"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> proposalChangedMeanwhile(ProposalChangedMeanwhile refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "ProposalChangedMeanwhile"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> reviewItemNotFound(ReviewItemNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ReviewItemNotFound"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> automaticAcceptanceNotFound(AutomaticAcceptanceNotFound refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "AutomaticAcceptanceNotFound"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> proposalNotFound(ProposalNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ProposalNotFound"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> teamSpaceConfiguredInRepository(TeamSpaceConfiguredInRepository refusal,
         HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "TeamSpaceConfiguredInRepository"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> deliveryChannelNotSupported(DeliveryChannelNotSupported refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "DeliveryChannelNotSupported", refusal.value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> microcksAddressInvalid(MicrocksAddressInvalid refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "MicrocksAddressInvalid"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractFilePatternInvalid(ContractFilePatternInvalid refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "ContractFilePatternInvalid", refusal.text()));
   }

   /**
    * A repository outside the team space's binding answers exactly as one that
    * does not exist (§11 Isolation): 404, no file listed.
    */
   @ServerExceptionMapper
   public RestResponse<Refusal> repositoryNotReached(RepositoryNotReached refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "RepositoryNotReached", refusal.repository().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> seedMissing(SeedMissing refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "SeedMissing", refusal.file(), refusal.key()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> prLanguageNotSupported(PrLanguageNotSupported refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "PrLanguageNotSupported", refusal.language()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> examplesModeNotSupported(ExamplesModeNotSupported refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ExamplesModeNotSupported", refusal.mode()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> dictionaryNotReadable(DictionaryNotReadable refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "DictionaryNotReadable", refusal.name().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> teamMemoryFull(TeamMemoryFull refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "TeamMemoryFull", refusal.teamSpaceId().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> learnedValueNotFound(LearnedValueNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "LearnedValueNotFound", refusal.field(), refusal.value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> observedValueNotFound(ObservedValueNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ObservedValueNotFound", refusal.field(), refusal.value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> memoryFileNotReadable(MemoryFileNotReadable refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "MemoryFileNotReadable", refusal.name().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> dictionaryNotFound(DictionaryNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "DictionaryNotFound", refusal.name()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> dictionaryLineEmpty(DictionaryLineEmpty refusal, HttpHeaders headers) {
      return answer(422,
            Messages.refusal(headers, "DictionaryLineEmpty", refusal.name().value(), String.valueOf(refusal.line())));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> confidenceThresholdInvalid(ConfidenceThresholdInvalid refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ConfidenceThresholdInvalid", refusal.text()));
   }

   /** A retention out of its bounds (§11 Données), naming the bound it breaks. */
   @ServerExceptionMapper
   public RestResponse<Refusal> retentionDaysInvalid(RetentionDaysInvalid refusal, HttpHeaders headers) {
      return answer(422,
            new Refusal("RetentionDaysInvalid",
                  Messages.text(Messages.of(headers), "RetentionDaysInvalid." + refusal.bound().name(), refusal.text(),
                        RetentionDays.minimum(), RetentionDays.maximum())));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> configurationNotEditable(ConfigurationNotEditable refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ConfigurationNotEditable"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> settingNotEditable(SettingNotEditable refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "SettingNotEditable", refusal.setting()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> configurationNotFound(ConfigurationNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ConfigurationNotFound"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> teamFolderOutdated(TeamFolderOutdated refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "TeamFolderOutdated", refusal.path(),
            refusal.base().branch().value(), refusal.base().repository().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> teamFolderUnchanged(TeamFolderUnchanged refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "TeamFolderUnchanged", refusal.path().value()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> notATeamSpaceMember(NotATeamSpaceMember refusal, HttpHeaders headers) {
      return answer(403, Messages.refusal(headers, "NotATeamSpaceMember", refusal.teamSpace()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> notAnAdministrator(NotAnAdministrator refusal, HttpHeaders headers) {
      return answer(403, Messages.refusal(headers, "NotAnAdministrator"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> teamSpaceNotChosen(TeamSpaceNotChosen refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "TeamSpaceNotChosen", CallerTeamSpace.HEADER));
   }

   /**
    * A failed check of E1.10 blocks the approval (P-I5): the message names each
    * failed check and what it found, in the person's language.
    */
   @ServerExceptionMapper
   public RestResponse<Refusal> deliveryBlocked(DeliveryBlocked refusal, HttpHeaders headers) {
      Language language = Messages.of(headers);
      String failed = refusal
            .failed().stream().map(
                  result -> Messages.text(language, "check." + result.check().code()) + " — "
                        + result.findings().stream().filter(finding -> finding.reason().fails())
                              .map(finding -> Messages.text(language, "finding." + finding.reason().code(),
                                    finding.path(), finding.detail()))
                              .collect(Collectors.joining("; ")))
            .collect(Collectors.joining(" ; "));
      return answer(409, Messages.refusal(headers, "DeliveryBlocked", failed));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pullRequestDescriptionFrozen(PullRequestDescriptionFrozen refusal,
         HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "PullRequestDescriptionFrozen"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pullRequestTitleMissing(PullRequestTitleMissing refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "PullRequestTitleMissing"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pullRequestTitleInvalid(PullRequestTitleInvalid refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "PullRequestTitleInvalid", refusal.limit()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pullRequestBodyTooLong(PullRequestBodyTooLong refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "PullRequestBodyTooLong", refusal.limit()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractFileMissing(ContractFileMissing refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "ContractFileMissing"));
   }

   /** A correction of a value the example does not carry (P-I8, E5.1). */
   @ServerExceptionMapper
   public RestResponse<Refusal> correctedValueNotTraced(CorrectedValueNotTraced refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "CorrectedValueNotTraced", refusal.path()));
   }

   /** A correction whose path the example cannot follow (E5.1). */
   @ServerExceptionMapper
   public RestResponse<Refusal> correctedPathNotWritable(CorrectedPathNotWritable refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "CorrectedPathNotWritable", refusal.path()));
   }

   /**
    * A correction whose value the schema of the contract refuses at its path
    * (E5.5): the message names the path and why.
    */
   @ServerExceptionMapper
   public RestResponse<Refusal> correctedValueOutOfContract(CorrectedValueOutOfContract refusal, HttpHeaders headers) {
      Language language = Messages.of(headers);
      String why = refusal.findings().stream().map(finding -> ConformanceView.message(finding, language))
            .collect(Collectors.joining("; "));
      return answer(422, Messages.refusal(headers, "CorrectedValueOutOfContract", refusal.path(), why));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pullRequestTextMissing(PullRequestTextMissing refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "PullRequestTextMissing"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> previewDigestMissing(PreviewDigestMissing refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "PreviewDigestMissing"));
   }

   /**
    * A generation sent more feature files than the bound allows (E1.3, §11
    * Innocuité).
    */
   @ServerExceptionMapper
   public RestResponse<Refusal> tooManyScenarioFiles(TooManyScenarioFiles refusal, HttpHeaders headers) {
      return answer(413, Messages.refusal(headers, "TooManyScenarioFiles", refusal.most()));
   }

   /**
    * A feature file longer than the bound allows, left unread (E1.3, §11
    * Innocuité).
    */
   @ServerExceptionMapper
   public RestResponse<Refusal> scenarioFileTooLong(ScenarioFileTooLong refusal, HttpHeaders headers) {
      return answer(413, Messages.refusal(headers, "ScenarioFileTooLong", refusal.path(), refusal.longest()));
   }

   /** A feature file holding no scenario the Gherkin reader can read (E1.3). */
   @ServerExceptionMapper
   public RestResponse<Refusal> scenarioFileWithoutScenario(ScenarioFileWithoutScenario refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ScenarioFileWithoutScenario", refusal.path()));
   }

   /** A feature file that is not UTF-8 text (E1.3). */
   @ServerExceptionMapper
   public RestResponse<Refusal> scenarioFileNotText(ScenarioFileNotText refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ScenarioFileNotText", refusal.path()));
   }

   /** A check of a feature file that carries none. */
   @ServerExceptionMapper
   public RestResponse<Refusal> scenarioFileMissing(ScenarioFileMissing refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "ScenarioFileMissing"));
   }

   private static RestResponse<Refusal> answer(int status, Refusal refusal) {
      return RestResponse.ResponseBuilder.<Refusal>create(status).entity(refusal).type(MediaType.APPLICATION_JSON_TYPE)
            .build();
   }
}
