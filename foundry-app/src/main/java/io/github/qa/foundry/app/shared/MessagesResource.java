package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.shared.Language;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;

/**
 * The web page's labels, from the message file of the language its user chose
 * (E1.21).
 */
@Path("/api/messages")
@Produces(MediaType.APPLICATION_JSON)
public class MessagesResource {

   @GET
   public UiMessages messages(HttpHeaders headers) {
      Language language = Messages.of(headers);
      return new UiMessages(language.tag(), Messages.ui(language));
   }
}
