package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import jakarta.ws.rs.core.Response;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/** Translates the refusals of the core into HTTP answers with their message. */
public class RefusalMappers {

   @ServerExceptionMapper
   public RestResponse<Refusal> contractNotSupported(ContractNotSupported refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ContractNotSupported"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> proposalNotFound(ProposalNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ProposalNotFound"));
   }

   private static RestResponse<Refusal> answer(int status, Refusal refusal) {
      return RestResponse.ResponseBuilder.create(Response.Status.fromStatusCode(status), refusal)
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }
}
