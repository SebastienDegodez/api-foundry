import { useEffect, useState } from 'react';
import { ApiCalendarScreen } from '../../calendar/ui/ApiCalendarScreen/ApiCalendarScreen';
import type { ApiCalendarViewModelInput } from '../../calendar/ui/useApiCalendarViewModel/useApiCalendarViewModel';
import { ApiChangesScreen } from '../../changes/ui/ApiChangesScreen/ApiChangesScreen';
import type { ApiChangesViewModelInput } from '../../changes/ui/useApiChangesViewModel/useApiChangesViewModel';
import { CatalogueScreen } from '../../catalogue/ui/CatalogueScreen/CatalogueScreen';
import { QualityScreen } from '../../catalogue/ui/QualityScreen/QualityScreen';
import { RecentChangesPageScreen } from '../../catalogue/ui/RecentChangesPageScreen/RecentChangesPageScreen';
import type { CatalogueViewModelInput } from '../../catalogue/ui/useCatalogueViewModel/useCatalogueViewModel';
import { ApiClaimScreen } from '../../claims/ui/ApiClaimScreen/ApiClaimScreen';
import { ClaimsToValidateScreen } from '../../claims/ui/ClaimsToValidateScreen/ClaimsToValidateScreen';
import { ClosedApiClaimsScreen } from '../../claims/ui/ClosedApiClaimsScreen/ClosedApiClaimsScreen';
import type { ApiClaimViewModelInput } from '../../claims/ui/useApiClaimViewModel/useApiClaimViewModel';
import type { ClaimsToValidateViewModelInput } from '../../claims/ui/useClaimsToValidateViewModel/useClaimsToValidateViewModel';
import type { ClosedApiClaimsViewModelInput } from '../../claims/ui/useClosedApiClaimsViewModel/useClosedApiClaimsViewModel';
import type { AgentCardGateway } from '../../agentCard/application/AgentCardGateway';
import { AgentCardScreen } from '../../agentCard/ui/AgentCardScreen/AgentCardScreen';
import { useApiAgentCard } from '../../agentCard/ui/useApiAgentCard/useApiAgentCard';
import type { GuidesGateway } from '../../guides/application/GuidesGateway';
import { GuidesScreen } from '../../guides/ui/GuidesScreen/GuidesScreen';
import { useApiGuides } from '../../guides/ui/useApiGuides/useApiGuides';
import { MigrationGuidesScreen } from '../../migrationGuides/ui/MigrationGuidesScreen/MigrationGuidesScreen';
import type { MigrationGuidesViewModelInput } from '../../migrationGuides/ui/useMigrationGuidesViewModel/useMigrationGuidesViewModel';
import { OperationPageScreen } from '../../operations/ui/OperationPageScreen/OperationPageScreen';
import type { OperationPageViewModelInput } from '../../operations/ui/useOperationPageViewModel/useOperationPageViewModel';
import { PartnerOpeningsScreen } from '../../partners/ui/PartnerOpeningsScreen/PartnerOpeningsScreen';
import type { PartnerOpeningsViewModelInput } from '../../partners/ui/usePartnerOpeningsViewModel/usePartnerOpeningsViewModel';
import type { PipelinesGateway } from '../../pipelines/application/PipelinesGateway';
import { ApiPipelinesScreen } from '../../pipelines/ui/ApiPipelinesScreen/ApiPipelinesScreen';
import { ProposedContractScreen } from '../../proposedContract/ui/ProposedContractScreen/ProposedContractScreen';
import type { ProposedContractViewModelInput } from '../../proposedContract/ui/useProposedContractViewModel/useProposedContractViewModel';
import { ApiRecetteScreen } from '../../recette/ui/ApiRecetteScreen/ApiRecetteScreen';
import type { ApiRecetteViewModelInput } from '../../recette/ui/useApiRecetteViewModel/useApiRecetteViewModel';
import { SdkScreen } from '../../sdk/ui/SdkScreen/SdkScreen';
import type { SdkViewModelInput } from '../../sdk/ui/useSdkViewModel/useSdkViewModel';
import { ContractScoreScreen } from '../../contractScore/ui/ContractScoreScreen/ContractScoreScreen';
import { ContributionScreen } from '../../contractScore/ui/ContributionScreen/ContributionScreen';
import type { ContributionViewModelInput } from '../../contractScore/ui/useContributionViewModel/useContributionViewModel';
import type { ContractScoreViewModelInput } from '../../contractScore/ui/useContractScoreViewModel/useContractScoreViewModel';
import { ApiVisibilityScreen } from '../../visibility/ui/ApiVisibilityScreen/ApiVisibilityScreen';
import type { ApiVisibilityViewModelInput } from '../../visibility/ui/useApiVisibilityViewModel/useApiVisibilityViewModel';

export type CatalogueWithChangesProps = Omit<CatalogueViewModelInput, 'onOpen' | 'round' | 'api'> & {
  api: CatalogueViewModelInput['api'] & ApiChangesViewModelInput['api'] & MigrationGuidesViewModelInput['api'] & OperationPageViewModelInput['api']
    & ProposedContractViewModelInput['api'] & ApiCalendarViewModelInput['api'] & SdkViewModelInput['api'] & PartnerOpeningsViewModelInput['api']
    & ApiVisibilityViewModelInput['api'] & ApiRecetteViewModelInput['api'] & ApiClaimViewModelInput['api'] & ClaimsToValidateViewModelInput['api']
    & ClosedApiClaimsViewModelInput['api'] & PipelinesGateway & ContractScoreViewModelInput['api']
    & ContributionViewModelInput['api'] & GuidesGateway & AgentCardGateway;
  // The team space the person works in, as it is written; none for who has a role in no space: only a space claims an API (A4.4),
  // and only who changes one validates the claim of another (A4.6).
  teamSpace?: string | undefined;
  // The page of an API, or of one of its operations, the search of the top bar found (EP-001-S05): the catalogue opens on it;
  // or the « Changements » page of an API a notice to the consumers points to (FR-303).
  opening?: { page?: 'operations' | 'changes' | 'agent' | 'quality'; name: string; operation: string | null } | null;
  // The page of the portal the screen opens on, and comes back to from the page of an API (EP-001-S17): the catalogue,
  // « Changements », the recent changes alone, or « Qualité », the APIs side by side.
  home?: 'catalogue' | 'changes' | 'quality';
  // Opens Generate, or the Audit, on the version of an API its points tell to improve.
  onGenerate?: ContractScoreViewModelInput['onGenerate'];
  onAudit?: ContractScoreViewModelInput['onAudit'];
  // Told whether the page of an API is open in place of the catalogue (the tutorial tours that page), and no longer once
  // the screen is gone.
  onApiPage?: (open: boolean) => void;
};

// The page of one API opened from the catalogue, by tabs (EP-001-S24): on its « Changements » (FR-301) with the
// « Calendrier » of its new version (EP-003-S10) and the migration guides of its breaking changes (FR-304), or on its
// operations (FR-103), on one of them when the search found it, or on its agent when the search found a skill, with who it is open to outside under « Partenaires »
// (FR-601), or on its « Qualité » from the page that compares the APIs; or the proposed contract of an API without contract (EP-001-S15, FR-107).
type Opened = { page: 'changes' | 'operations' | 'agent' | 'quality' | 'proposed'; name: string; operation?: string | null };

// The catalogue of the portal, its recent changes or its quality, and the page of an API that replaces it while it is open, a new
// screen for each API.
export const CatalogueWithChanges = ({ api, labels, onRefusal, opening = null, home = 'catalogue', teamSpace, onApiPage, onGenerate, onAudit }: CatalogueWithChangesProps) => {
  const [opened, setOpened] = useState<Opened | null>(() => opening && { ...opening, page: opening.page ?? 'operations' });
  // The APIs that received an owner from here: the catalogue is read again after each.
  const [validated, setValidated] = useState(0);
  const apiPage = opened !== null && opened.page !== 'proposed';
  useEffect(() => {
    onApiPage?.(apiPage);
    return () => onApiPage?.(false);
  }, [apiPage, onApiPage]);
  const guides = useApiGuides(api, apiPage ? opened.name : null);
  const agent = useApiAgentCard(api, apiPage ? opened.name : null);
  const back = () => setOpened(null);
  if (opened === null && home === 'changes') {
    return <RecentChangesPageScreen api={api} labels={labels} onRefusal={onRefusal} onChanges={name => setOpened({ page: 'changes', name })} />;
  }
  if (opened === null && home === 'quality') {
    return <QualityScreen api={api} labels={labels} onRefusal={onRefusal} onQuality={name => setOpened({ page: 'quality', name })} />;
  }
  if (opened === null) {
    return (
      <CatalogueScreen api={api} labels={labels} onRefusal={onRefusal} round={validated}
        notice={teamSpace ? <ClaimsToValidateScreen api={api} labels={labels} onValidated={() => setValidated(count => count + 1)} /> : null}
        onOpen={(page, name) => setOpened({ page, name })} />
    );
  }
  if (opened.page === 'proposed') {
    return <ProposedContractScreen api={api} name={opened.name} labels={labels} onRefusal={onRefusal} onBack={back} />;
  }
  // EP-001-S24: one page per API, by tabs; « Changements » is the page of its changes, with the calendar of its new version
  // and the migration guides of its breaking changes.
  const changes = (
    <>
      <ApiChangesScreen api={api} name={opened.name} labels={labels} onRefusal={onRefusal} onBack={back} />
      <ApiCalendarScreen key={`calendar-${opened.name}`} api={api} name={opened.name} labels={labels} onRefusal={onRefusal} />
      <MigrationGuidesScreen key={opened.name} api={api} name={opened.name} labels={labels} onRefusal={onRefusal} />
    </>
  );
  // Who works in no team space any more, theirs being archived, still reads what became of its claim (A2.2).
  const claims = (ownerless: boolean) => (
    <>
      {teamSpace ? <ApiClaimScreen key={`claim-${opened.name}`} api={api} name={opened.name} ownerless={ownerless} labels={labels} teamSpace={teamSpace} /> : null}
      <ClosedApiClaimsScreen key={`closed-claims-${opened.name}`} api={api} name={opened.name} labels={labels} />
    </>
  );
  return (
    <OperationPageScreen key={opened.name} api={api} name={opened.name} operation={opened.operation ?? null} labels={labels} onRefusal={onRefusal}
      onBack={back} tab={opened.page} changesPanel={changes}
      sdkPanel={(
        <>
          <SdkScreen key={`sdk-${opened.name}`} api={api} name={opened.name} labels={labels} onRefusal={onRefusal} />
          <ApiPipelinesScreen key={`pipelines-${opened.name}`} api={api} name={opened.name} labels={labels} />
        </>
      )}
      guidesPanel={guides ? <GuidesScreen key={`guides-${opened.name}`} api={api} name={opened.name} guides={guides} labels={labels} onRefusal={onRefusal} /> : null}
      agentPanel={agent ? <AgentCardScreen agent={agent} labels={labels} /> : null}
      partnersPanel={<PartnerOpeningsScreen key={`partners-${opened.name}`} api={api} name={opened.name} labels={labels} onRefusal={onRefusal} />}
      claimPanels={{ ownerless: claims(true), owned: claims(false) }}
      recettePanel={<ApiRecetteScreen key={`recette-${opened.name}`} api={api} name={opened.name} labels={labels} onRefusal={onRefusal} />}
      scorePanel={(
        <>
          <ContractScoreScreen key={`score-${opened.name}`} api={api} name={opened.name} labels={labels} onGenerate={onGenerate} onAudit={onAudit} />
          <ContributionScreen key={`contribution-${opened.name}`} api={api} name={opened.name} labels={labels} />
        </>
      )}
      visibilityPanel={<ApiVisibilityScreen key={`visibility-${opened.name}`} api={api} name={opened.name} labels={labels} onRefusal={onRefusal} />} />
  );
};
