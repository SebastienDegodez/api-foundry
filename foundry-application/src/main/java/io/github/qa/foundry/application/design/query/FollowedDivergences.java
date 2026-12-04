package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.ApiDivergences;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.DivergenceView;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.OperationDivergences;
import io.github.qa.foundry.domain.design.DivergenceChoice;
import io.github.qa.foundry.domain.design.DivergenceDecided;
import io.github.qa.foundry.domain.design.DivergenceDecisions;
import io.github.qa.foundry.domain.design.DivergenceField;
import io.github.qa.foundry.domain.design.DivergenceFollowUp;
import io.github.qa.foundry.domain.design.DivergenceHandling;
import io.github.qa.foundry.domain.design.DivergenceKey;
import io.github.qa.foundry.domain.design.DivergenceLocation;
import io.github.qa.foundry.domain.design.DivergencePlace;
import io.github.qa.foundry.domain.design.DivergencePoint;
import io.github.qa.foundry.domain.design.DivergenceRule;
import io.github.qa.foundry.domain.design.DivergenceSubject;
import io.github.qa.foundry.domain.design.FieldPath;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The divergences a team space sees now ({@code ListFieldDivergences}: its own
 * and common APIs only, §11 Isolation), each with what follows it by the team's
 * divergence settings and the decisions of its journal (E2.6, E2.10). Shared by
 * the follow-ups, the decisions, the test proposal and the departures of a
 * contract. Reads only.
 */
public final class FollowedDivergences {
   /** The decisions a team space's journal keeps at most (§11 Audit). */
   public static final int LIMIT = 10_000;

   private final ListFieldDivergencesHandler divergences;
   private final TeamDivergenceSettings settings;
   private final DivergenceDecisionJournal journal;

   public FollowedDivergences(ListFieldDivergencesHandler divergences, TeamDivergenceSettings settings,
         DivergenceDecisionJournal journal) {
      this.divergences = divergences;
      this.settings = settings;
      this.journal = journal;
   }

   /** The divergences of this team space and their follow-up. */
   public Followed of(TeamSpaceId teamSpaceId) {
      FieldDivergenceList listed = divergences.handle(new ListFieldDivergences(teamSpaceId));
      DivergenceHandling handling = settings.handlingOf(teamSpaceId);
      List<DivergenceDecided> journaled = journal.decisions(teamSpaceId, LIMIT);
      DivergenceDecisions decisions = new DivergenceDecisions(journaled);
      List<FollowedDivergence> followed = listed.apis().stream()
            .flatMap(
                  api -> api.operations().stream()
                        .flatMap(operation -> operation.divergences().stream()
                              .flatMap(divergence -> followed(api, operation, divergence, handling, decisions))))
            .toList();
      return new Followed(handling, decisions, journaled.size(), followed);
   }

   private static Stream<FollowedDivergence> followed(ApiDivergences api, OperationDivergences operation,
         DivergenceView divergence, DivergenceHandling handling, DivergenceDecisions decisions) {
      DivergenceReference reference = new DivergenceReference(api.apiName(), api.apiVersion(), operation.operation(),
            divergence.part(), divergence.location(), divergence.field(), divergence.rule());
      return subject(reference).stream().map(subject -> new FollowedDivergence(api, reference, divergence, subject,
            decisions.followUp(subject, handling), decisions.on(subject)));
   }

   /**
    * The divergence this reference names, as the journal keeps it: none when its
    * location or its rule is not one the catalogue knows.
    */
   static Optional<DivergenceSubject> subject(DivergenceReference reference) {
      Optional<DivergenceLocation> location = Arrays.stream(DivergenceLocation.values())
            .filter(known -> known.identifier().equals(reference.location())).findFirst();
      Optional<DivergenceRule> rule = Arrays.stream(DivergenceRule.values())
            .filter(known -> known.identifier().equals(reference.rule())).findFirst();
      return location
            .flatMap(at -> rule
                  .map(found -> new DivergenceSubject(ApiIdentity.of(reference.apiName(), reference.apiVersion()),
                        new DivergencePoint(new OperationKey(reference.operation()), new DivergenceKey(
                              new DivergencePlace(reference.part(), new DivergenceField(at, path(reference.field()))),
                              found)))));
   }

   private static FieldPath path(String field) {
      return field.isEmpty() ? FieldPath.root() : new FieldPath(Arrays.asList(field.split("\\.", -1)));
   }

   /** The divergences of a team space, its settings and its decisions. */
   public record Followed(DivergenceHandling handling, DivergenceDecisions decisions, int journaled,
         List<FollowedDivergence> divergences) {
      public Followed {
         divergences = List.copyOf(divergences);
      }

      /** The divergence this reference names, if the team space sees it now. */
      public Optional<FollowedDivergence> find(DivergenceReference reference) {
         return divergences.stream().filter(followed -> followed.reference().equals(reference)).findFirst();
      }

      /** The divergences of this API. */
      public List<FollowedDivergence> of(ApiIdentity api) {
         return divergences.stream().filter(followed -> followed.subject().api().equals(api)).toList();
      }
   }

   /**
    * One divergence: the API it diverges in, its reference, its view, the subject
    * the journal keeps, what follows it and the decision standing on it.
    */
   public record FollowedDivergence(ApiDivergences api, DivergenceReference reference, DivergenceView divergence,
         DivergenceSubject subject, DivergenceFollowUp followUp, Optional<DivergenceDecided> decided) {
      /** The choice standing on it, none when nobody decided. */
      public Optional<DivergenceChoice> choice() {
         return decided.map(standing -> standing.verdict().choice());
      }

      /** Its follow-up, as the screens read it. */
      public FollowUpView view() {
         return new FollowUpView(reference, followUp.treatment().identifier(), followUp.alerts(),
               followUp.pullRequest().identifier(), followUp.awaitsDecision(choice()),
               choice().map(DivergenceChoice::identifier).orElse("none"),
               decided.map(standing -> standing.stamp().decider().name()),
               decided.map(standing -> standing.stamp().decidedAt().toString()));
      }
   }
}
