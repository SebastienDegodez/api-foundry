package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.api.ContractDepartures.AdditionView;
import io.github.qa.foundry.application.design.api.ContractDepartures.Additions;
import io.github.qa.foundry.application.design.api.ContractDepartures.DepartureView;
import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.application.design.query.ContractCoverage.UndocumentedOperationView;
import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import io.github.qa.foundry.application.design.query.DivergenceNotFound;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.ApiDivergences;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.ValueView;
import io.github.qa.foundry.application.design.query.FollowedDivergences;
import io.github.qa.foundry.application.design.query.FollowedDivergences.FollowedDivergence;
import io.github.qa.foundry.application.design.query.ListFieldDivergencesHandler;
import io.github.qa.foundry.application.design.query.MeasureContractCoverage;
import io.github.qa.foundry.application.design.query.MeasureContractCoverageHandler;
import io.github.qa.foundry.domain.design.ContractUpdateMode;
import io.github.qa.foundry.domain.design.PatternStatus;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Locale;
import java.util.stream.Stream;

/**
 * Handles {@link RetrieveContractDepartures} (E2.10, E2.13): the divergences of
 * that API the team space sees now that go into its contract — those a person
 * judged the contract outdated on and, in the « alert and PR » and « PR only »
 * modes, those nobody judged yet; never an ignored one nor one whose
 * implementation was judged suspect. Each carries the values its divergence
 * names only: a withheld value never leaves Test design (§11 Données). In the «
 * add the new operations » mode, the operations its bound flows use and the
 * contract does not document ({@code MeasureContractCoverage}), at most
 * {@link #ADDITIONS}, each with its path parameters and the status most of its
 * calls got (E2.13), and only along with a divergence that departs, and on a
 * path pattern a person confirmed or corrected (E2.12): an update nobody asked
 * for adds nothing, and an operation on a pattern only proposed is listed as
 * left out, so that the preview says so. An API the team space sees no
 * divergence of is {@link DivergenceNotFound} (§11 Isolation). Reads only.
 */
public final class RetrieveContractDeparturesHandler {
   /** The operations an update adds at most. */
   public static final int ADDITIONS = 100;
   private static final String PROPOSED = PatternStatus.PROPOSED.name().toLowerCase(Locale.ROOT);

   private final FollowedDivergences followed;
   private final MeasureContractCoverageHandler coverage;

   public RetrieveContractDeparturesHandler(ListFieldDivergencesHandler divergences, TeamDivergenceSettings settings,
         DivergenceDecisionJournal journal, MeasureContractCoverageHandler coverage) {
      this.followed = new FollowedDivergences(divergences, settings, journal);
      this.coverage = coverage;
   }

   public ContractDepartures handle(RetrieveContractDepartures query) {
      ApiIdentity api = query.api();
      FollowedDivergences.Followed team = followed.of(query.teamSpaceId());
      List<FollowedDivergence> divergences = team.of(api);
      ApiDivergences read = divergences.stream().findFirst().map(FollowedDivergence::api)
            .orElseThrow(() -> new DivergenceNotFound(api.displayName()));
      ContractUpdateMode update = team.handling().policy().update();
      List<DepartureView> departures = divergences.stream()
            .filter(divergence -> divergence.followUp().departs(divergence.choice()))
            .map(RetrieveContractDeparturesHandler::departure).toList();
      return new ContractDepartures(read.source(), read.artifact(), update.identifier(), departures,
            update.addsOperations() && !departures.isEmpty() ? additions(query, read) : Additions.none());
   }

   private Additions additions(RetrieveContractDepartures query, ApiDivergences read) {
      List<UndocumentedOperationView> undocumented = coverage
            .handle(MeasureContractCoverage.of(query.teamSpaceId(), ApiIdentity.of(read.apiName(), read.apiVersion())))
            .apis().stream().filter(api -> api.apiName().equals(read.apiName())
                  && api.apiVersion().equals(read.apiVersion()) && api.source().equals(read.source()))
            .flatMap(api -> api.undocumented().stream()).toList();
      return new Additions(views(undocumented.stream().filter(operation -> !PROPOSED.equals(operation.status()))),
            views(undocumented.stream().filter(operation -> PROPOSED.equals(operation.status()))));
   }

   private static List<AdditionView> views(Stream<UndocumentedOperationView> operations) {
      return operations.limit(ADDITIONS).map(operation -> new AdditionView(operation.method(), operation.pattern(),
            operation.parameters(), operation.response())).toList();
   }

   private static DepartureView departure(FollowedDivergence divergence) {
      var reference = divergence.reference();
      return new DepartureView(reference.operation(), reference.part(), reference.location(), reference.field(),
            reference.rule(), divergence.divergence().values().stream().map(ValueView::value).toList());
   }
}
