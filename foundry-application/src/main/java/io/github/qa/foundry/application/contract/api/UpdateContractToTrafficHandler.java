package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.domain.contract.CorrectionOutcome;
import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.application.design.api.ContractDepartures;
import io.github.qa.foundry.application.design.api.ContractDepartures.AdditionView;
import io.github.qa.foundry.application.design.api.ContractDepartures.DepartureView;
import io.github.qa.foundry.application.design.api.LocatedTeamContract;
import io.github.qa.foundry.application.design.api.RetrieveContractDepartures;
import io.github.qa.foundry.application.design.api.RetrieveContractDeparturesHandler;
import io.github.qa.foundry.application.design.api.RetrieveTeamContract;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import io.github.qa.foundry.domain.contract.CompatibilityClassifier;
import io.github.qa.foundry.domain.contract.ContractDeparture;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.DepartedField;
import io.github.qa.foundry.domain.contract.DepartureCause;
import io.github.qa.foundry.domain.contract.EnumExtension;
import io.github.qa.foundry.domain.contract.FieldPlace;
import io.github.qa.foundry.domain.contract.FieldTrail;
import io.github.qa.foundry.domain.contract.OperationAddition;
import io.github.qa.foundry.domain.contract.RequiredRelease;
import io.github.qa.foundry.domain.contract.StatusDeclaration;
import io.github.qa.foundry.domain.contract.TrafficCorrection;
import io.github.qa.foundry.domain.contract.TrafficCorrectionPlan;
import io.github.qa.foundry.domain.contract.TrafficCorrector;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Arrays;
import java.util.List;
import java.util.stream.Stream;

/**
 * Handles {@link UpdateContractToTraffic} (E2.10, E2.13): what the contract of
 * that API departs from in the traffic the team space sees (Test design's
 * {@code RetrieveContractDepartures}), the contract as its source holds it now
 * ({@link ContractNoLongerFound} otherwise) and still the caller's to change,
 * its own or a common API ({@code ApiOwnedByAnotherTeam} otherwise), the edits
 * the domain decides applied to its original text by the
 * {@link ContractEditor}, every other line kept byte for byte. One correction
 * per departure and per addition, cited {@code diff.classifier v1}. Writes
 * nothing, records nothing.
 */
public final class UpdateContractToTrafficHandler {
   private static final String CITATION = CompatibilityClassifier.ALGORITHM.text();
   private static final String SEPARATOR = " · ";

   private final RetrieveContractDeparturesHandler departures;
   private final RetrieveTeamContractHandler contracts;
   private final ContractEditor editor;

   public UpdateContractToTrafficHandler(RetrieveContractDeparturesHandler departures,
         RetrieveTeamContractHandler contracts, ContractEditor editor) {
      this.departures = departures;
      this.contracts = contracts;
      this.editor = editor;
   }

   public ContractCorrection handle(UpdateContractToTraffic query) {
      TeamSpaceId teamSpaceId = query.teamSpaceId();
      ApiIdentity api = query.api();
      ContractDepartures departed = departures.handle(new RetrieveContractDepartures(teamSpaceId, api));
      LocatedTeamContract located = contracts
            .handle(new RetrieveTeamContract(teamSpaceId, departed.source(), departed.artifact(), api))
            .orElseThrow(() -> new ContractNoLongerFound(api.displayName()));
      located.contract().owner().requireChangeBy(teamSpaceId, api);
      String current = located.contract().content();
      TrafficCorrectionPlan planned = new TrafficCorrector()
            .plan(Stream.concat(departed.departures().stream().map(UpdateContractToTrafficHandler::departure),
                  departed.additions().added().stream().map(UpdateContractToTrafficHandler::addition)).toList());
      EditedContract edited = planned.edits().isEmpty()
            ? new EditedContract(current, List.of())
            : editor.edit(current, planned.edits());
      return new ContractCorrection(api.displayName(), api, departed.source(), departed.artifact(), located.branch(),
            current, edited.revised(),
            Stream.concat(
                  planned.refusing(edited.refused()).values().stream().map(UpdateContractToTrafficHandler::view),
                  departed.additions().awaitingPattern().stream().map(UpdateContractToTrafficHandler::awaiting))
                  .toList());
   }

   /**
    * An operation the update leaves out until a person confirms or corrects its
    * path pattern (E2.12): said, never dropped silently.
    */
   private static FindingCorrectionView awaiting(AdditionView addition) {
      String operation = addition.method() + " " + addition.pattern();
      return new FindingCorrectionView(TrafficCorrector.OPERATION_NOT_DOCUMENTED, CITATION, List.of(operation),
            operation, 0, 1, CorrectionOutcome.PATTERN_NOT_CONFIRMED.identifier(), "");
   }

   private static ContractDeparture departure(DepartureView departure) {
      List<String> names = departure.field().isEmpty() ? List.of() : Arrays.asList(departure.field().split("\\.", -1));
      return new ContractDeparture(
            new DepartedField(new OperationKey(departure.operation()),
                  new FieldPlace(departure.part(), new FieldTrail(departure.location(), names))),
            new DepartureCause(departure.rule(), departure.values()));
   }

   private static ContractDeparture addition(AdditionView addition) {
      return new ContractDeparture(
            new DepartedField(new OperationKey(addition.method() + " " + addition.pattern()),
                  new FieldPlace(addition.response(), new FieldTrail("path", addition.parameters()))),
            new DepartureCause(TrafficCorrector.OPERATION_NOT_DOCUMENTED, List.of()));
   }

   private static FindingCorrectionView view(TrafficCorrection correction) {
      ContractDeparture departure = correction.departure();
      String operation = departure.field().operation().value();
      return new FindingCorrectionView(departure.cause().rule(), CITATION,
            Stream.concat(Stream.of(place(departure)), departure.cause().values().stream()).toList(), operation, 0, 1,
            correction.verdict().outcome().identifier(),
            correction.verdict().edit().map(UpdateContractToTrafficHandler::change).orElse(""));
   }

   /**
    * « 201 · status », « request · customer.email », « 201 · header x-request-id
    * », « 202 ».
    */
   private static String place(ContractDeparture departure) {
      FieldPlace place = departure.field().place();
      FieldTrail trail = place.trail();
      if (TrafficCorrector.OPERATION_NOT_DOCUMENTED.equals(departure.cause().rule())) {
         return departure.field().operation().value();
      }
      if ("status".equals(trail.location())) {
         return place.part();
      }
      String field = "body".equals(trail.location()) ? trail.text() : trail.location() + " " + trail.text();
      return place.part() + SEPARATOR + field;
   }

   private static String change(ContractEdit edit) {
      return switch (edit) {
         case EnumExtension extension -> String.join(", ", extension.values());
         case RequiredRelease release -> release.field().place().trail().text();
         case StatusDeclaration declaration -> declaration.response().status();
         case OperationAddition addition -> addition.operation().value();
         default -> "";
      };
   }
}
