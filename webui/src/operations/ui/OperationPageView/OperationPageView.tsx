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
// The operations Événements of an API are listed in its menu by their direction, « PUB » or « SUB », without link (Q4).
// An API no team owns has neither tab nor action: its four facts, and what gives it a team (A4.2).
// Read only; every expression is a row of the ViewModel.
import { useRef, type KeyboardEvent, type ReactNode } from 'react';
import type { ApiTab, OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { ApiExamplesTab } from '../ApiExamplesTab/ApiExamplesTab';
import { ApiOperationsTab } from '../ApiOperationsTab/ApiOperationsTab';
import { ApiQualityTab } from '../ApiQualityTab/ApiQualityTab';
import { UnownedApi } from '../UnownedApi/UnownedApi';

// The panel « Essayer » of the operation chosen, once opened, which the screen builds (EP-001-S08).
// The content of the tab « Changements », which app/ builds from the changes of the API (EP-001-S24), and of the tab « SDK »
// (EP-004-S02).
export type OperationPageViewProps = {
  viewModel: OperationPageViewModel; trialPanel?: ReactNode; changesPanel?: ReactNode; sdkPanel?: ReactNode; partnersPanel?: ReactNode;
  visibilityPanel?: ReactNode; recettePanel?: ReactNode;
};

export const OperationPageView = ({
  viewModel: vm, trialPanel = null, changesPanel = null, sdkPanel = null, partnersPanel = null, visibilityPanel = null, recettePanel = null,
}: OperationPageViewProps) => {
  const { label } = vm;
  const tabs = useRef<Record<string, HTMLButtonElement | null>>({});
  // The arrows move from tab to tab, Home and End to the first and the last, as the tabs pattern of WAI-ARIA asks.
  const onTabKey = (event: KeyboardEvent<HTMLButtonElement>, from: ApiTab) => {
    const keys = vm.tabs.map(tab => tab.key);
    const at = keys.indexOf(from);
    const moves: Record<string, number> = { ArrowRight: at + 1, ArrowLeft: at - 1 + keys.length, Home: 0, End: keys.length - 1 };
    const to = moves[event.key];
    if (to === undefined) {
      return;
    }
    event.preventDefault();
    const next = keys[to % keys.length] ?? from;
    vm.chooseTab(next);
    tabs.current[next]?.focus();
  };
  return (
    <section id="operations" aria-labelledby="operations-title">
      <header id="api-header" className="api-header">
        <nav className="crumbs" aria-label={label('ui.operations.title')}>
          <button type="button" className="link" onClick={vm.back}>{label('ui.operations.catalogue')}</button>
          {' › '}
          {vm.chosen === null || vm.tab !== 'operations' ? vm.name : <button type="button" className="link" onClick={vm.backToApi}>{vm.name}</button>}
          {vm.tab === 'operations' && vm.operation?.group ? ` › ${vm.operation.group}` : null}
        </nav>
        <div className="identity">
          <h2 id="operations-title">{vm.name}</h2>
          {vm.header ? (
            <>
              {vm.header.protocol ? <span className={`chip protocol ${vm.header.protocolKey}`}>{vm.header.protocol}</span> : null}
              <span className="chip owner">{vm.header.owner}</span>
              <span className="chip version">{vm.header.version}</span>
            </>
          ) : null}
          {vm.header && !vm.unowned ? visibilityPanel : null}
        </div>
      </header>
      {vm.unowned ? <UnownedApi label={label} imported={vm.unowned} /> : (
      <>
      <div id="api-tabs" className="tabs" role="tablist" aria-label={label('ui.api.tabs', vm.name)}>
        {vm.tabs.map(tab => (
          <button key={tab.key} type="button" role="tab" id={`api-tab-${tab.key}`} aria-controls={`api-panel-${tab.key}`}
            aria-selected={tab.key === vm.tab} tabIndex={tab.key === vm.tab ? 0 : -1}
            ref={element => { tabs.current[tab.key] = element; }} onClick={() => vm.chooseTab(tab.key)} onKeyDown={event => onTabKey(event, tab.key)}>
            {tab.label}
          </button>
        ))}
      </div>
      <div className="panel" role="tabpanel" id={`api-panel-${vm.tab}`} aria-labelledby={`api-tab-${vm.tab}`}>
        {vm.tab === 'operations' ? <ApiOperationsTab vm={vm} trialPanel={trialPanel} recettePanel={recettePanel} /> : null}
        {vm.tab === 'examples' ? <ApiExamplesTab vm={vm} /> : null}
        {vm.tab === 'sdk' ? sdkPanel : null}
        {vm.tab === 'changes' ? changesPanel : null}
        {vm.tab === 'quality' ? <ApiQualityTab vm={vm} /> : null}
        {vm.tab === 'partners' ? partnersPanel : null}
      </div>
      </>
      )}
    </section>
  );
};
