package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.Optional;

/**
 * The corrections that bring a contract in line with its traffic, one per
 * departure, in their order (E2.10, E2.13).
 */
public record TrafficCorrectionPlan(List<TrafficCorrection> values) {
   public TrafficCorrectionPlan {
      values = List.copyOf(values);
   }

   /** The edits of the corrected departures, in their order. */
   public List<ContractEdit> edits() {
      return values.stream().map(correction -> correction.verdict().edit()).flatMap(Optional::stream).toList();
   }

   /**
    * This plan once the editor applied it: an edit it could not apply leaves its
    * departure as it is, {@link CorrectionOutcome#LAYOUT_NOT_SUPPORTED}.
    */
   public TrafficCorrectionPlan refusing(List<ContractEdit> refused) {
      return new TrafficCorrectionPlan(values
            .stream().map(
                  correction -> correction.verdict().edit().filter(refused::contains)
                        .map(edit -> new TrafficCorrection(correction.departure(),
                              CorrectionVerdict.left(CorrectionOutcome.LAYOUT_NOT_SUPPORTED)))
                        .orElse(correction))
            .toList());
   }
}
