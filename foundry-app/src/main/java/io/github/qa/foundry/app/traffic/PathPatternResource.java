package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.design.command.ConfirmPathPattern;
import io.github.qa.foundry.application.design.command.ConfirmPathPatternHandler;
import io.github.qa.foundry.application.design.command.CorrectPathPattern;
import io.github.qa.foundry.application.design.command.CorrectPathPatternHandler;
import io.github.qa.foundry.application.design.command.PathDecisionsFull;
import io.github.qa.foundry.application.design.command.PathPatternNotFound;
import io.github.qa.foundry.application.design.query.ListPathPatterns;
import io.github.qa.foundry.application.design.query.ListPathPatternsHandler;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.design.PathCorrectionInvalid;
import io.github.qa.foundry.domain.design.PathPatternInvalid;
import io.quarkus.security.identity.SecurityIdentity;
import jakarta.ws.rs.BadRequestException;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;
import java.util.function.Predicate;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The path patterns of the caller's team space (E2.8, E2.12; zone 2 of the
 * Sources screen): read, confirmed or corrected by the caller, who is the
 * decider of the journal. Translates the request into the use cases' inputs;
 * the rules live in Test design.
 */
@Path("/api/traffic/path-patterns")
@Produces(MediaType.APPLICATION_JSON)
public class PathPatternResource {
   private final ListPathPatternsHandler listPathPatterns;
   private final ConfirmPathPatternHandler confirmPathPattern;
   private final CorrectPathPatternHandler correctPathPattern;
   private final CallerTeamSpace caller;
   private final SecurityIdentity identity;

   public PathPatternResource(ListPathPatternsHandler listPathPatterns, ConfirmPathPatternHandler confirmPathPattern,
         CorrectPathPatternHandler correctPathPattern, CallerTeamSpace caller, SecurityIdentity identity) {
      this.listPathPatterns = listPathPatterns;
      this.confirmPathPattern = confirmPathPattern;
      this.correctPathPattern = correctPathPattern;
      this.caller = caller;
      this.identity = identity;
   }

   @GET
   public PathPatternsView patterns() {
      return PathPatternsView.of(listPathPatterns.handle(new ListPathPatterns(caller.teamSpaceId())));
   }

   @POST
   @Path("/confirmation")
   @Consumes(MediaType.APPLICATION_JSON)
   public PathPatternsView confirm(PathPatternRequest request) {
      PathPatternRequest named = required(request, confirmation -> true, "pattern is required");
      return PathPatternsView
            .of(confirmPathPattern.handle(new ConfirmPathPattern(caller.teamSpaceId(), named.pattern(), decider())));
   }

   @POST
   @Path("/correction")
   @Consumes(MediaType.APPLICATION_JSON)
   public PathPatternsView correct(PathPatternRequest request) {
      PathPatternRequest named = required(request, correction -> correction.corrected() != null,
            "pattern and corrected are required");
      return PathPatternsView.of(correctPathPattern.handle(
            new CorrectPathPattern(caller.teamSpaceId(), named.pattern(), named.corrected().strip(), decider())));
   }

   private Decider decider() {
      return new Decider(identity.getPrincipal().getName());
   }

   private static PathPatternRequest required(PathPatternRequest request, Predicate<PathPatternRequest> complete,
         String message) {
      return Optional.ofNullable(request).filter(named -> named.pattern() != null).filter(complete)
            .orElseThrow(() -> new BadRequestException(message));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pathPatternNotFound(PathPatternNotFound refusal, HttpHeaders headers) {
      return refused(404, Messages.refusal(headers, "PathPatternNotFound", refusal.pattern()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pathPatternInvalid(PathPatternInvalid refusal, HttpHeaders headers) {
      return refused(400, Messages.refusal(headers, "PathPatternInvalid", refusal.text()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pathCorrectionInvalid(PathCorrectionInvalid refusal, HttpHeaders headers) {
      return refused(400, Messages.refusal(headers, "PathCorrectionInvalid", refusal.proposed(), refusal.corrected()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> pathDecisionsFull(PathDecisionsFull refusal, HttpHeaders headers) {
      return refused(409, Messages.refusal(headers, "PathDecisionsFull", refusal.limit()));
   }

   private static RestResponse<Refusal> refused(int status, Refusal refusal) {
      return RestResponse.ResponseBuilder.<Refusal>create(status).entity(refusal).type(MediaType.APPLICATION_JSON_TYPE)
            .build();
   }
}
