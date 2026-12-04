package io.github.qa.foundry.application.feature.deliverypreview;

import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.CheckResult;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import java.util.ArrayList;
import java.util.EnumMap;
import java.util.List;
import java.util.Map;

/**
 * Double of the gateway DeliveryChecks for the acceptance tests: the format
 * checks (OpenAPI, APIExamples schema, operation keys, Arazzo) answer what the
 * scenario scripts, passed otherwise; the domain then adds its own checks on
 * the files' text. The real format checks are proven by
 * ParsedDeliveryChecksTest on the reference invalid files and by
 * DeliveryChecksApiIT.
 */
public final class ScriptedDeliveryChecks implements DeliveryChecks {
   private static final List<DeliveryCheck> FORMAT_CHECKS = List.of(DeliveryCheck.OPENAPI_VALID,
         DeliveryCheck.API_EXAMPLES_VALID, DeliveryCheck.OPERATION_KEYS_CONFORM, DeliveryCheck.ARAZZO_VALID);

   private final Map<DeliveryCheck, List<CheckFinding>> scripted = new EnumMap<>(DeliveryCheck.class);

   /** A format check finds this in the candidate's files. */
   public void finds(DeliveryCheck check, CheckFinding finding) {
      scripted.computeIfAbsent(check, unscripted -> new ArrayList<>()).add(finding);
   }

   @Override
   public CheckReport check(DeliveryCandidate candidate) {
      return candidate.report(FORMAT_CHECKS.stream()
            .map(check -> new CheckResult(check, scripted.getOrDefault(check, List.of()))).toList());
   }
}
