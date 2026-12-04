package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.query.BindTrafficFlows;
import io.github.qa.foundry.application.design.query.BindTrafficFlowsHandler;
import io.github.qa.foundry.application.design.query.TrafficFlowBindings;
import io.github.qa.foundry.app.proposal.ProposalView;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamples;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamplesHandler;
import io.github.qa.foundry.application.design.command.TrafficCandidatesNotFound;
import io.github.qa.foundry.application.design.query.ListTrafficCandidates;
import io.github.qa.foundry.application.design.query.ListTrafficCandidatesHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.application.traffic.query.SummarizeTrafficReception;
import io.github.qa.foundry.application.traffic.query.SummarizeTrafficReceptionHandler;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import jakarta.ws.rs.BadRequestException;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.Context;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.net.URI;
import java.util.List;
import java.util.Optional;
import java.util.UUID;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The traffic of the caller's team space (E2.1, E2.3, E2.7): its traffic
 * listener and the Collector configuration that reaches it (zones 3 and 4 of
 * the Sources screen, PRD §19), the exchanges it received, each flow bound to
 * its contract (E2.4), and the candidate examples they give each API, opened as
 * a proposal to review. Translates the request into the use cases' inputs; the
 * rules live in Traffic observation and Test design.
 */
@Path("/api/traffic")
@Produces(MediaType.APPLICATION_JSON)
public class TrafficResource {
   private final SummarizeTrafficReceptionHandler summarizeReception;
   private final ListObservedExchangesHandler listObservedExchanges;
   private final ListTrafficCandidatesHandler listTrafficCandidates;
   private final ProposeTrafficExamplesHandler proposeTrafficExamples;
   private final RetrieveProposalHandler retrieveProposal;
   private final BindTrafficFlowsHandler bindTrafficFlows;
   private final CallerTeamSpace caller;
   private final String endpoint;
   @Context
   HttpHeaders headers;

   public TrafficResource(SummarizeTrafficReceptionHandler summarizeReception,
         ListObservedExchangesHandler listObservedExchanges, ListTrafficCandidatesHandler listTrafficCandidates,
         ProposeTrafficExamplesHandler proposeTrafficExamples, RetrieveProposalHandler retrieveProposal,
         BindTrafficFlowsHandler bindTrafficFlows, CallerTeamSpace caller,
         @ConfigProperty(name = "foundry.otlp.endpoint") String endpoint) {
      this.summarizeReception = summarizeReception;
      this.listObservedExchanges = listObservedExchanges;
      this.listTrafficCandidates = listTrafficCandidates;
      this.proposeTrafficExamples = proposeTrafficExamples;
      this.retrieveProposal = retrieveProposal;
      this.bindTrafficFlows = bindTrafficFlows;
      this.caller = caller;
      this.endpoint = endpoint;
   }

   @GET
   public TrafficView listener() {
      return TrafficView.of(summarizeReception.handle(new SummarizeTrafficReception(caller.teamSpaceId())), endpoint);
   }

   @GET
   @Path("/exchanges")
   public List<ObservedExchange> exchanges() {
      return listObservedExchanges.handle(new ListObservedExchanges(caller.teamSpaceId()));
   }

   /**
    * Each flow of the team space bound to its contract, or listed unmatched
    * (E2.4): zone 2 of the Sources screen, zone 5 of Contract vs traffic.
    */
   @GET
   @Path("/bindings")
   public TrafficFlowBindings bindings() {
      return bindTrafficFlows.handle(new BindTrafficFlows(caller.teamSpaceId()));
   }

   @GET
   @Path("/candidates")
   public TrafficCandidatesView candidates() {
      return TrafficCandidatesView.of(listTrafficCandidates.handle(new ListTrafficCandidates(caller.teamSpaceId())),
            caller.teamSpaceId());
   }

   @POST
   @Path("/candidates")
   @Consumes(MediaType.APPLICATION_JSON)
   public RestResponse<ProposalView> open(CandidatesRequest request) {
      ApiIdentity api = Optional.ofNullable(request)
            .filter(named -> named.apiName() != null && named.apiVersion() != null)
            .map(named -> ApiIdentity.of(named.apiName(), named.apiVersion()))
            .orElseThrow(() -> new BadRequestException("apiName and apiVersion are required"));
      String proposalId = UUID.randomUUID().toString();
      proposeTrafficExamples.handle(new ProposeTrafficExamples(proposalId, caller.teamSpaceId(), api));
      return RestResponse.ResponseBuilder.<ProposalView>created(URI.create("/api/proposals/" + proposalId))
            .entity(ProposalView.of(
                  retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposalId), caller.teamSpaceId())),
                  headers))
            .build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> trafficCandidatesNotFound(TrafficCandidatesNotFound refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(404)
            .entity(Messages.refusal(headers, "TrafficCandidatesNotFound", refusal.api().displayName()))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }
}
