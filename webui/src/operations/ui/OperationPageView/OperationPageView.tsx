// The page of an API and of its operations (FR-103, FR-105, NFR-03), as the mock-up draws it
// (docs/portal/maquettes/portal-api.png): on the left, the name of the API and its operations by group, each by its verb in
// a chip and its path; in the middle, the way back to the catalogue (« Catalogue › api › group »), the operation chosen
// titled by its verb and path, its traffic counted, dated, and one table of the fields of its request (« Champ », « Type »,
// « Règle », and « Vu dans le trafic » once the operation was observed, EP-001-S11, never an alert), the services seen
// calling it in that traffic, dated (EP-003-S01), then its examples
// reviewed and delivered, each « relu et livré », and apart those the team's rule accepted, « accepté par la règle
// automatique, non relu » (EP-001-S07); a verified one « vérifié », with the badge « ✓ Rejoué dans Microcks » by its name and
// the day of its last test, the card titled « Exemples vérifiés » once all are (EP-001-S13); on the right, the card of the API with the date of the last pass
// (« ancienne » once stale) and its operations observed in the traffic counted, then the address of its mock with
// « Copier ». An operation the version in force no longer holds is said, with the way back to the page of the API. Once an
// operation is chosen, a dark card « Pour votre agent IA » under the mock offers « Copier le contexte pour un agent », the
// same page in Markdown (EP-002-S01), and the card of the mock « Essayer », which opens the panel of the trial of the
// operation on its mock under its examples (EP-001-S08). The page is organised in tabs under its header, as the mock-up
// of the SDK draws it (docs/portal/maquettes/portal-sdk.png, EP-001-S24): the way back to the catalogue, the name of the
// API with its protocol, its team and its version in chips, then « Opérations » (the page above), « Exemples » (the
// examples of every operation, grouped by operation), « Changements » (the page of the changes, which app/ builds) and
// « Qualité » (the dated summary of the audit, never its detail, and the contract / traffic divergences by operation).
// The operations Événements of an API are listed in its menu by their direction, « PUB » or « SUB »; the one chosen shows its channel in place of the
// fields of a request, without mock, trial nor context for an agent.
// An API no team owns has neither tab nor action: its four facts, and what gives it a team (A4.2).
// Read only; every expression is a row of the ViewModel.
import type { ReactNode } from 'react';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { ApiExamplesTab } from '../ApiExamplesTab/ApiExamplesTab';
import { ApiHeader } from '../ApiHeader/ApiHeader';
import { ApiOperationsTab } from '../ApiOperationsTab/ApiOperationsTab';
import { ApiQualityTab } from '../ApiQualityTab/ApiQualityTab';
import { ApiTabList } from '../ApiTabList/ApiTabList';
import { UnownedApi } from '../UnownedApi/UnownedApi';

// The panel « Essayer » of the operation chosen, once opened, which the screen builds (EP-001-S08).
// The content of the tab « Changements », which app/ builds from the changes of the API (EP-001-S24), and of the tab « SDK »
// (EP-004-S02).
export type OperationPageViewProps = {
  viewModel: OperationPageViewModel; trialPanel?: ReactNode;
  // The channel of the operation chosen of an Events API, which the screen builds.
  protocolPanel?: ReactNode; changesPanel?: ReactNode; sdkPanel?: ReactNode; partnersPanel?: ReactNode;
  visibilityPanel?: ReactNode; recettePanel?: ReactNode; scorePanel?: ReactNode;
  // The claim of the API by the team space of the person (A4.4), which app/ builds: the one drawn depends on whether a team owns the API.
  claimPanels?: { ownerless: ReactNode; owned: ReactNode } | null;
  // The content of the tab « Guides », which app/ builds from the guides of the API.
  guidesPanel?: ReactNode;
  // The content of the tab « Agent », which app/ builds from the card of the agent of the API.
  agentPanel?: ReactNode;
};

export const OperationPageView = ({
  viewModel: vm, trialPanel = null, protocolPanel = null, changesPanel = null, sdkPanel = null, partnersPanel = null, visibilityPanel = null, recettePanel = null, scorePanel = null, claimPanels = null, guidesPanel = null, agentPanel = null,
}: OperationPageViewProps) => {
  return (
    <section id="operations" aria-labelledby="operations-title">
      <ApiHeader vm={vm} visibilityPanel={visibilityPanel} />
      {vm.unowned ? <UnownedApi label={vm.label} imported={vm.unowned} claimPanel={claimPanels?.ownerless} /> : (
        <>
          {vm.header ? claimPanels?.owned : null}
          <ApiTabList vm={vm} />
          <div className="panel" role="tabpanel" id={`api-panel-${vm.tab}`} aria-labelledby={`api-tab-${vm.tab}`}>
            {vm.tab === 'operations' ? <ApiOperationsTab vm={vm} trialPanel={trialPanel} protocolPanel={protocolPanel} recettePanel={recettePanel} /> : null}
            {vm.tab === 'guides' ? guidesPanel : null}
            {vm.tab === 'agent' ? agentPanel : null}
            {vm.tab === 'examples' ? <ApiExamplesTab vm={vm} /> : null}
            {vm.tab === 'sdk' ? sdkPanel : null}
            {vm.tab === 'changes' ? changesPanel : null}
            {vm.tab === 'quality' ? <ApiQualityTab vm={vm} scorePanel={scorePanel} /> : null}
            {vm.tab === 'partners' ? partnersPanel : null}
          </div>
        </>
      )}
    </section>
  );
};
