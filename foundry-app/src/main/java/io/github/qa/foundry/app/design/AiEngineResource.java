package io.github.qa.foundry.app.design;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.query.AiEngines;
import io.github.qa.foundry.application.design.query.ListAiEngines;
import io.github.qa.foundry.application.design.query.ListAiEnginesHandler;
import io.github.qa.foundry.domain.shared.AiProvider;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.List;

/**
 * Zone 6 of the Context screen, « AI, optional » (E4.5): the AI engines the
 * instance enables and the one the caller's team space uses, if any. Read only:
 * the team chooses in {@code .foundry/config.yaml}.
 */
@Path("/api/ai-engines")
@Produces(MediaType.APPLICATION_JSON)
public class AiEngineResource {
   private final ListAiEnginesHandler listAiEngines;
   private final CallerTeamSpace caller;

   public AiEngineResource(ListAiEnginesHandler listAiEngines, CallerTeamSpace caller) {
      this.listAiEngines = listAiEngines;
      this.caller = caller;
   }

   @GET
   public AiEnginesView engines() {
      AiEngines engines = listAiEngines.handle(new ListAiEngines(caller.teamSpaceId()));
      return new AiEnginesView(engines.engines().stream()
            .map(engine -> new EngineView(engine.provider().identifier(), engine.model())).toList(),
            engines.chosen().map(AiProvider::identifier).orElse(null));
   }

   /** The engines the instance enables, and the provider the space uses. */
   public record AiEnginesView(List<EngineView> engines, String chosen) {
   }

   /** An enabled engine: its provider and its model. */
   public record EngineView(String provider, String model) {
   }
}
