package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.contract.port.AuditsKept;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.OwnedApi;
import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.application.teamcontext.api.DeclaredContractFiles;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFiles;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySource;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiOwner;
import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * The audits a team space keeps, as the API ownership rule lets it see them now
 * (§11 Isolation): an audit of an API Microcks imported is shown only while the
 * API's current owner admits the team (its own, or common), so an API whose
 * importer moved to another team stops showing its audit at once, and so does
 * an API Microcks no longer holds. While Microcks does not answer, the list
 * keeps the team's last audits as they were made (by then they were the
 * team's), without telling which are common; their findings fail closed
 * ({@code MicrocksUnavailable}). An audit of a contract read in a repository is
 * checked against the repository it was read from: shown only while that
 * repository is still the team's declared one and its owner admits the team. A
 * repository an administrator has since bound to another team, or a team that
 * has since declared another repository (whose contracts could not be read
 * yet), hides it, and its findings answer {@link ContractAuditNotFound}: an
 * audit of one repository is never shown, nor corrected, as another's. The part
 * of each source follows the primary source the team designates (E2.4).
 */
public final class OwnedAudits {
   private final ContractAudits audits;
   private final ApiOwnership ownership;
   private final RetrieveDeclaredContractFilesHandler declared;
   private final RetrievePrimarySourceHandler primarySource;

   public OwnedAudits(ContractAudits audits, ApiOwnership ownership, RetrieveDeclaredContractFilesHandler declared,
         RetrievePrimarySourceHandler primarySource) {
      this.audits = audits;
      this.ownership = ownership;
      this.declared = declared;
      this.primarySource = primarySource;
   }

   /**
    * The overview of the audits the team sees, each audit of a common API marked
    * so.
    */
   public AuditOverview overview(TeamSpaceId teamSpaceId, List<String> unreached, List<String> unreadable) {
      Optional<Map<ApiIdentity, ApiOwner>> owners = owners();
      return AuditOverview.of(shown(teamSpaceId, owners), unreached, unreadable,
            owners.map(OwnedAudits::common).orElse(Set.of()), primarySource(teamSpaceId));
   }

   /**
    * The audit of that key, when the team sees it now;
    * {@link ContractAuditNotFound} otherwise, the same refusal as for another team
    * space's contract.
    */
   public ContractAudited one(TeamSpaceId teamSpaceId, String contract) {
      AuditsKept kept = audits.kept(teamSpaceId);
      ContractAudited audited = kept.audits().stream().filter(audit -> audit.key().equals(contract)).findFirst()
            .orElseThrow(() -> new ContractAuditNotFound(contract));
      if (audited.source() == SourceKind.GIT && !repositoryAdmits(teamSpaceId, kept)) {
         throw new ContractAuditNotFound(contract);
      }
      if (audited.source() == SourceKind.MICROCKS && !ownerOf(audited).admits(teamSpaceId)) {
         throw new ContractAuditNotFound(contract);
      }
      return audited;
   }

   /**
    * The audit of that key, as {@link #one}, when its contract is the primary
    * source of its API (E2.4); {@link ContractIsSecondarySource}, naming the key
    * of the primary copy, when it is the secondary.
    */
   public ContractAudited primary(TeamSpaceId teamSpaceId, String contract) {
      ContractAudited audited = one(teamSpaceId, contract);
      List<ContractAudited> shown = shown(teamSpaceId, owners());
      if (SourceRoles.of(shown, primarySource(teamSpaceId)).of(audited).equals(SourceRoles.SECONDARY)) {
         throw new ContractIsSecondarySource(contract, SourceRoles.primaryKeyOf(audited, shown));
      }
      return audited;
   }

   /**
    * The audits the team sees now: those of the repository they were read from
    * while it is still declared and its owner admits the team, those of an API
    * Microcks holds while its owner admits the team; all of them, as they were
    * made, while Microcks does not answer.
    */
   private List<ContractAudited> shown(TeamSpaceId teamSpaceId, Optional<Map<ApiIdentity, ApiOwner>> owners) {
      AuditsKept snapshot = audits.kept(teamSpaceId);
      boolean repository = repositoryAdmits(teamSpaceId, snapshot);
      List<ContractAudited> kept = snapshot.audits().stream()
            .filter(audited -> audited.source() != SourceKind.GIT || repository).toList();
      return owners.map(known -> kept.stream().filter(audited -> shown(audited, teamSpaceId, known)).toList())
            .orElse(kept);
   }

   private PrimarySource primarySource(TeamSpaceId teamSpaceId) {
      return primarySource.handle(new RetrievePrimarySource(teamSpaceId));
   }

   /**
    * Whether the repository the git audits were read from is still the team's
    * declared repository and its owner admits the team now; no repository read or
    * declared, no audit of it shown.
    */
   private boolean repositoryAdmits(TeamSpaceId teamSpaceId, AuditsKept kept) {
      return kept.readFrom()
            .filter(read -> declared.handle(new RetrieveDeclaredContractFiles(teamSpaceId))
                  .map(DeclaredContractFiles::repository).filter(read::equals).isPresent())
            .map(read -> ownership.ofRepository(read).admits(teamSpaceId)).orElse(false);
   }

   private ApiOwner ownerOf(ContractAudited audited) {
      try {
         return ownership.ofImported(audited.audit().contract().api());
      } catch (ImportedApiNotFound gone) {
         throw new ContractAuditNotFound(audited.key());
      }
   }

   private static boolean shown(ContractAudited audited, TeamSpaceId teamSpaceId, Map<ApiIdentity, ApiOwner> owners) {
      return audited.source() != SourceKind.MICROCKS
            || Optional.ofNullable(owners.get(audited.audit().contract().api()))
                  .filter(owner -> owner.admits(teamSpaceId)).isPresent();
   }

   private static Set<ApiIdentity> common(Map<ApiIdentity, ApiOwner> owners) {
      return owners.entrySet().stream().filter(owner -> owner.getValue().isCommon()).map(Map.Entry::getKey)
            .collect(Collectors.toUnmodifiableSet());
   }

   /**
    * The owner of each API Microcks holds; none while Microcks does not answer.
    */
   private Optional<Map<ApiIdentity, ApiOwner>> owners() {
      try {
         return Optional.of(ownership.imported().stream()
               .collect(Collectors.toMap(OwnedApi::api, OwnedApi::owner, (first, second) -> first)));
      } catch (MicrocksUnavailable unavailable) {
         return Optional.empty();
      }
   }
}
