package io.github.qa.foundry.application.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinks;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.teamcontext.api.TeamLinks.ParameterView;
import io.github.qa.foundry.application.teamcontext.api.TeamLinks.TeamLinkView;
import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles.DeclaredLink;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * The links a team declares in {@code .foundry/dictionaries/links.yaml} (E3.4),
 * within the bounds of a hostile file: 200 entries, 20 parameters an entry, 300
 * characters a text; an entry over them or missing a part is skipped alone.
 */
class RetrieveTeamLinksTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");

   @Test
   void eachEntryIsReadAsWrittenTrimmedInFileOrder() {
      assertEquals(
            List.of(new TeamLinkView("POST /orders", "GET /orders/{orderId}",
                  List.of(new ParameterView("orderId", "$response.body#/id"),
                        new ParameterView("at", "$response.body#/at")))),
            read(List.of(link(" POST /orders ", " GET /orders/{orderId} ", " orderId ", " $response.body#/id ", "at",
                  "$response.body#/at"))));
   }

   @Test
   void anEntryMissingAPartOrOverTheBoundsIsSkippedAlone() {
      String longest = "x".repeat(300);
      List<DeclaredLink> links = List.of(link("POST /a", "GET /b", "p", "$response.body#/p"),
            link("", "GET /b", "p", "e"), link("POST /a", " ", "p", "e"), link(null, "GET /b", "p", "e"),
            link("POST /a", null, "p", "e"), new DeclaredLink("POST /a", "GET /b", null),
            new DeclaredLink("POST /a", "GET /b", new LinkedHashMap<>()), link("POST /a", "GET /b", "", "e"),
            link("POST /a", "GET /b", "p", null), link(longest + "x", "GET /b", "p", "e"),
            link("POST /a", longest + "x", "p", "e"), link("POST /a", "GET /b", longest + "x", "e"),
            link("POST /a", "GET /b", "p", longest + "x"), link(longest, longest, longest, longest),
            new DeclaredLink("POST /a", "GET /b", parameters(20)),
            new DeclaredLink("POST /a", "GET /b", parameters(21)));

      assertEquals(List.of("POST /a 1", longest + " 1", "POST /a 20"),
            read(links).stream().map(link -> link.operation() + " " + link.parameters().size()).toList());
   }

   @Test
   void onlyTheFirstTwoHundredEntriesAreRead() {
      List<DeclaredLink> links = Stream
            .concat(IntStream.range(0, 200).mapToObj(index -> link("POST /a", "GET /b", "p", "e")),
                  Stream.of(link("POST /c", "GET /d", "p", "e")))
            .toList();

      assertEquals(200, read(links).size());
      assertEquals(List.of(), read(links).stream().filter(link -> link.operation().equals("POST /c")).toList());
   }

   private static List<TeamLinkView> read(List<DeclaredLink> links) {
      return new RetrieveTeamLinksHandler(team -> team.equals(TEAM) ? links : List.of())
            .handle(new RetrieveTeamLinks(TEAM)).links();
   }

   private static DeclaredLink link(String operation, String target, String... parameters) {
      SequencedMap<String, String> written = new LinkedHashMap<>();
      for (int at = 0; at < parameters.length; at += 2) {
         written.put(parameters[at], parameters[at + 1]);
      }
      return new DeclaredLink(operation, target, written);
   }

   private static SequencedMap<String, String> parameters(int count) {
      SequencedMap<String, String> written = new LinkedHashMap<>();
      IntStream.range(0, count).forEach(index -> written.put("p" + index, "$response.body#/p" + index));
      return written;
   }
}
