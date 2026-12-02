package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.design.ContractWithoutOperation;
import io.github.qa.foundry.domain.design.DuplicateOperation;
import io.github.qa.foundry.domain.design.TechniqueNotSupported;
import io.github.qa.foundry.domain.proposal.ApprovalRefused;
import io.github.qa.foundry.domain.proposal.ArchiveUnavailable;
import io.github.qa.foundry.domain.proposal.ProposalAlreadyApproved;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ReviewItemNotFound;
import io.github.qa.foundry.domain.shared.ExamplesModeNotSupported;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.PrLanguageNotSupported;
import io.github.qa.foundry.domain.teamcontext.SeedMissing;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/** Translates the refusals of the core into HTTP answers with their message. */
public class RefusalMappers {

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

   @ServerExceptionMapper
   public RestResponse<Refusal> importedApiNotFound(ImportedApiNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ImportedApiNotFound", refusal.api().displayName()));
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
   public RestResponse<Refusal> reviewItemNotFound(ReviewItemNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ReviewItemNotFound"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> proposalNotFound(ProposalNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ProposalNotFound"));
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
   public RestResponse<Refusal> notATeamSpaceMember(NotATeamSpaceMember refusal, HttpHeaders headers) {
      return answer(403, Messages.refusal(headers, "NotATeamSpaceMember", refusal.teamSpace()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> teamSpaceNotChosen(TeamSpaceNotChosen refusal, HttpHeaders headers) {
      return answer(400, Messages.refusal(headers, "TeamSpaceNotChosen", CallerTeamSpace.HEADER));
   }

   private static RestResponse<Refusal> answer(int status, Refusal refusal) {
      return RestResponse.ResponseBuilder.<Refusal>create(status).entity(refusal).type(MediaType.APPLICATION_JSON_TYPE)
            .build();
   }
}
