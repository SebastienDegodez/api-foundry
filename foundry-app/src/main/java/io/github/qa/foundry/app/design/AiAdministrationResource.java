package io.github.qa.foundry.app.design;

import io.github.qa.foundry.app.shared.CallerAdministrator;
import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.design.query.AiUsage;
import io.github.qa.foundry.application.design.query.ListAiProviders;
import io.github.qa.foundry.application.design.query.ListAiProvidersHandler;
import io.github.qa.foundry.application.design.query.ListAiUsage;
import io.github.qa.foundry.application.design.query.ListAiUsageHandler;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.time.Clock;
import java.time.Duration;
import java.util.List;

/**
 * The Administration screen of the AI providers (E4.5, §11 Audit; PRD §19,
 * Administration : fournisseurs IA): the providers the instance enables, the
 * team spaces each serves and the AI calls of the last thirty days. Only an
 * administrator reads it ({@link CallerAdministrator}).
 */
@Path("/api/admin")
@Produces(MediaType.APPLICATION_JSON)
public class AiAdministrationResource {
   static final Duration USAGE_PERIOD = Duration.ofDays(30);

   private final ListAiProvidersHandler listProviders;
   private final ListAiUsageHandler listUsage;
   private final CallerAdministrator administrator;

   public AiAdministrationResource(ListAiProvidersHandler listProviders, ListAiUsageHandler listUsage,
         CallerAdministrator administrator) {
      this.listProviders = listProviders;
      this.listUsage = listUsage;
      this.administrator = administrator;
   }

   @GET
   @Path("ai-providers")
   public ProvidersView providers() {
      administrator.check();
      return new ProvidersView(listProviders.handle(new ListAiProviders()).engines().stream()
            .map(AiAdministrationResource::provider).toList());
   }

   @GET
   @Path("ai-usage")
   public UsageView usage() {
      administrator.check();
      AiUsage usage = listUsage.handle(new ListAiUsage(Clock.systemUTC().instant().minus(USAGE_PERIOD)));
      return new UsageView(USAGE_PERIOD.toDays(),
            usage.providers().stream()
                  .map(provider -> new ProviderCallsView(provider.provider().identifier(), provider.calls())).toList(),
            usage.latest().stream().map(AiAdministrationResource::call).toList(),
            usage.unreadable().stream().map(TeamSpaceId::value).toList(), usage.listed());
   }

   private static ProviderView provider(EnabledEngine engine) {
      return new ProviderView(engine.provider().identifier(), engine.model(), engine.connection().endpoint(),
            engine.connection().credential(), engine.spaces().isEvery(),
            engine.spaces().named().stream().map(TeamSpaceId::value).toList());
   }

   private static CallView call(AiCallEntry entry) {
      return new CallView(entry.teamSpaceId().value(), entry.at().toString(), entry.call().provider().identifier(),
            entry.call().model(), entry.call().skill(), entry.call().input(), entry.call().score().text());
   }

   /** The providers the instance enables. */
   public record ProvidersView(List<ProviderView> providers) {
   }

   /**
    * An enabled provider: its model, endpoint, where its secret comes from (never
    * the secret), and the team spaces it serves: every one, or those named.
    */
   public record ProviderView(String provider, String model, String endpoint, String credential, boolean everySpace,
         List<String> spaces) {
   }

   /**
    * The AI calls of the period: per provider, then the latest; the team spaces
    * whose journal could not be read, left out of both; and whether the journals
    * could be listed at all.
    */
   public record UsageView(long days, List<ProviderCallsView> providers, List<CallView> latest, List<String> unreadable,
         boolean listed) {
   }

   /** How many calls a provider received over the period. */
   public record ProviderCallsView(String provider, long calls) {
   }

   /**
    * One AI call: its team space, time, provider, model, skill, input and score.
    */
   public record CallView(String teamSpace, String at, String provider, String model, String skill, String input,
         String score) {
   }
}
