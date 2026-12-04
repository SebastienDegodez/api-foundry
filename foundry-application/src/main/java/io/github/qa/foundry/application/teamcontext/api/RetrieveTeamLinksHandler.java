package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.api.TeamLinks.ParameterView;
import io.github.qa.foundry.application.teamcontext.api.TeamLinks.TeamLinkView;
import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles;
import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles.DeclaredLink;
import java.util.Objects;
import java.util.stream.Stream;

/**
 * Handles {@link RetrieveTeamLinks} from the team space's own
 * {@code .foundry/dictionaries/links.yaml}, read again on every call (E3.4): at
 * most {@value #MOST_LINKS} entries, each with at most
 * {@value #MOST_PARAMETERS} parameters and an operation, a target, a name and
 * an expression of at most {@value #LONGEST_TEXT} characters; an entry missing
 * its operation, its target or its parameters, or over these bounds, is skipped
 * alone.
 */
public final class RetrieveTeamLinksHandler {
   static final int MOST_LINKS = 200;
   static final int MOST_PARAMETERS = 20;
   static final int LONGEST_TEXT = 300;

   private final TeamLinkFiles files;

   public RetrieveTeamLinksHandler(TeamLinkFiles files) {
      this.files = files;
   }

   public TeamLinks handle(RetrieveTeamLinks query) {
      return new TeamLinks(files.links(query.teamSpaceId()).stream().limit(MOST_LINKS)
            .filter(RetrieveTeamLinksHandler::readable).map(RetrieveTeamLinksHandler::view).toList());
   }

   private static boolean readable(DeclaredLink link) {
      return link.parameters() != null && !link.parameters().isEmpty() && link.parameters().size() <= MOST_PARAMETERS
            && Stream
                  .concat(Stream.of(link.operation(), link.target()),
                        link.parameters().entrySet().stream()
                              .flatMap(entry -> Stream.of(entry.getKey(), entry.getValue())))
                  .allMatch(RetrieveTeamLinksHandler::written);
   }

   private static boolean written(String text) {
      return Objects.nonNull(text) && !text.isBlank() && text.length() <= LONGEST_TEXT;
   }

   private static TeamLinkView view(DeclaredLink link) {
      return new TeamLinkView(link.operation().strip(), link.target().strip(), link.parameters().entrySet().stream()
            .map(entry -> new ParameterView(entry.getKey().strip(), entry.getValue().strip())).toList());
   }
}
