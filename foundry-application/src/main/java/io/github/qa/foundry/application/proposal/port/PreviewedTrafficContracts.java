package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;

/**
 * The contracts consolidated from traffic that a person previewed (E2.4,
 * E1.10), kept a short while by the digest of their document, which names their
 * flow, so that the download gives the very document read even when the traffic
 * moved or was forgotten since (§11 Innocuité: the exchange log is bounded).
 * Each team space sees only its own (§11 Isolation); a preview kept past its
 * time, or pushed out by newer ones, is no longer there.
 */
public interface PreviewedTrafficContracts {
   void keep(TeamSpaceId teamSpaceId, String digest, ConsolidatedContract contract);

   Optional<ConsolidatedContract> previewed(TeamSpaceId teamSpaceId, String digest);
}
