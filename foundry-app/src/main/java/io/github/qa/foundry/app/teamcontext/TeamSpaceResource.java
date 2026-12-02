package io.github.qa.foundry.app.teamcontext;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.teamcontext.query.DictionaryList;
import io.github.qa.foundry.application.teamcontext.query.ListDictionaries;
import io.github.qa.foundry.application.teamcontext.query.ListDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSettings;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSettingsHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamSettings;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;

/** The caller's team space: its settings and its dictionaries. */
@Path("/api/team-space")
@Produces(MediaType.APPLICATION_JSON)
public class TeamSpaceResource {
   private final RetrieveTeamSettingsHandler retrieveSettings;
   private final ListDictionariesHandler listDictionaries;
   private final CallerTeamSpace caller;

   public TeamSpaceResource(RetrieveTeamSettingsHandler retrieveSettings, ListDictionariesHandler listDictionaries,
         CallerTeamSpace caller) {
      this.caller = caller;
      this.retrieveSettings = retrieveSettings;
      this.listDictionaries = listDictionaries;
   }

   @GET
   public TeamSettings settings() {
      return retrieveSettings.handle(new RetrieveTeamSettings(caller.teamSpaceId()));
   }

   @GET
   @Path("dictionaries")
   public DictionaryList dictionaries() {
      return listDictionaries.handle(new ListDictionaries(caller.teamSpaceId()));
   }
}
