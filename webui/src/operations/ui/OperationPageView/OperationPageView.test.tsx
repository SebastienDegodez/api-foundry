import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { anOperationTrial } from '../../../testing/fakeFoundryApi';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { OperationPageView } from './OperationPageView';

afterEach(cleanup);

const viewModel = (overrides: Partial<OperationPageViewModel> = {}): OperationPageViewModel => ({
  label: (key, ...parameters) => `[${[key, ...parameters].join(' ')}]`,
  name: 'acme-payments',
  header: { protocol: 'REST', protocolKey: 'rest', owner: 'payments-team', version: 'v2.3.0' },
  unowned: null,
  tabs: [{ key: 'operations', label: 'Opérations' }, { key: 'examples', label: 'Exemples' }, { key: 'quality', label: 'Qualité' }],
  tab: 'operations',
  chooseTab: vi.fn(),
  examples: [],
  quality: null,
  card: 'payments-team · version 2.3.0',
  cardFacts: [
    { key: 'owner', term: 'Propriétaire', detail: 'payments-team', stale: false },
    { key: 'contract', term: 'Contrat', detail: 'acme/payments-contracts · v2.3.0', stale: false },
    { key: 'traffic', term: 'Trafic', detail: 'pas encore compté', stale: false },
    { key: 'audit', term: 'Audit', detail: 'audit : 0 erreur, 2 avertissements · audité le 2026-12-09 à 10:20', stale: false },
    { key: 'updated', term: 'Mise à jour', detail: 'vérifié le 2026-12-09 10:40', stale: false }
  ],
  events: false,
  graphQl: false,
  grpc: false,
  mockUrl: 'https://microcks.acme.internal/rest/acme-payments/2.3.0',
  copied: false,
  contextCopied: false,
  trial: null,
  contractOfTrial: null,
  trialOpen: false,
  groups: [
    { name: 'remboursements', operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', verb: 'POST', path: '/refunds' }] },
    { name: 'Sans groupe', operations: [{ operation: 'GET /health', key: 'GET /health', group: null, verb: 'GET', path: '/health' }] }
  ],
  chosen: null,
  operation: null,
  notFound: null,
  choose: vi.fn(),
  backToApi: vi.fn(),
  copy: vi.fn(),
  copyContext: vi.fn(),
  exampleTabs: null,
  showExample: vi.fn(),
  showAllExamples: vi.fn(),
  contract: null,
  microcksUrl: null,
  openTrial: vi.fn(),
  closeTrial: vi.fn(),
  back: vi.fn(),
  ...overrides
});

const refunds = {
  name: 'refunds.create', key: 'POST /refunds', verb: 'POST', path: '/refunds', group: 'remboursements', rows: [
    { key: 'path paymentId', name: 'paymentId', place: 'chemin', type: 'chaîne', rule: 'requis', seen: null, added: null, meaning: { deprecated: null, description: null, values: [] } },
    { key: 'body amount', name: 'amount', place: null, type: 'entier en centimes', rule: 'requis · de 1 à 99 999 999', seen: null, added: null, meaning: { deprecated: null, description: null, values: [] } }
  ],
  answers: null, access: null, mockSkipsAccess: false, awaitsMeanings: false, divergences: '0 écart contrat / trafic · vérifié il y a 2 h',
  examples: { title: '[ui.operations.examples]', subtitle: null, reviewed: [], automatic: [] },
  traffic: null,
  trafficStale: false,
  seenColumn: false,
  consumers: null,
  description: null
};

const plain = { verified: false, badge: null, replayed: null, exchange: null };

const reviewedExamples = {
  title: '[ui.operations.examples]',
  subtitle: null,
  reviewed: [
    { key: 'remboursement-total', name: 'remboursement-total', kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire',
      standing: 'relu et livré', by: 'relu par Inès Garnier le 2026-12-08', tab: 'remboursement-total', ...plain },
    { key: 'montant-superieur-au-paiement', name: 'montant-superieur-au-paiement', kind: 'erreur 422', technique: 'technique : Erreurs déclarées',
      provenance: 'provenance : technique', standing: 'relu et livré', by: 'relu par Inès Garnier le 2026-12-08', tab: 'montant-superieur-au-paiement · 422', ...plain }],
  automatic: [
    { key: 'remboursement-partiel', name: 'remboursement-partiel', kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire',
      standing: 'accepté par la règle automatique, non relu', by: 'livré le 2026-12-10', tab: 'remboursement-partiel', ...plain }]
};

// EP-001-S13: every reviewed example of the operation verified, as the ViewModel writes them.
const verifiedExamples = {
  title: 'Exemples vérifiés',
  subtitle: '2 exemples · chacun rejoué dans Microcks',
  reviewed: ['refund-25-eur', 'refund-full'].map(name => ({
    key: name, name, kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire', standing: 'vérifié',
    by: 'relu par Inès le 2026-12-02', verified: true, badge: '✓ Rejoué dans Microcks', replayed: 'Rejoué dans Microcks le 2026-12-08', tab: name, exchange: null })),
  automatic: []
};

describe('OperationPageView', () => {
  // EP-001-S18 (FR-103): under the title, as the mock-up draws it; as text, and nothing without one.
  it('shows the description of the operation under its title as plain text, and nothing without one', () => {
    const { container, rerender } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: { ...refunds, description: '<i>Rembourse</i> un paiement.' } })} />);
    const description = container.querySelector('header.title + p.description');
    expect(description?.textContent).toBe('<i>Rembourse</i> un paiement.');
    expect(description?.querySelector('i')).toBeNull();
    rerender(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds })} />);
    expect(container.querySelector('.description')).toBeNull();
  });

  // EP-001-S23 (AC-01): the card of the API lists, term by term, its owner, its contract, its traffic, its audit and the
  // date of the last pass, as the mock-up draws it.
  it('shows on the right the card of the API, term by term, then the address of its mock to copy', () => {
    const copy = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ copy })} />);
    expect(screen.getByRole('heading', { level: 2, name: 'acme-payments' })).toBeTruthy();
    expect(container.querySelector('aside .card.api h4')?.textContent).toBe('[ui.operations.card.title]');
    const card = container.querySelector('aside .card.api dl') as HTMLElement;
    expect(within(card).getAllByRole('term').map(term => term.textContent)).toEqual(['Propriétaire', 'Contrat', 'Trafic', 'Audit', 'Mise à jour']);
    expect(within(card).getAllByRole('definition').map(detail => detail.textContent)).toEqual([
      'payments-team', 'acme/payments-contracts · v2.3.0', 'pas encore compté', 'audit : 0 erreur, 2 avertissements · audité le 2026-12-09 à 10:20',
      'vérifié le 2026-12-09 10:40']);
    expect(container.querySelector('aside .card.mock h4')?.textContent).toBe('[ui.operations.mock]');
    expect(container.querySelector('aside .card.mock code')?.textContent).toBe('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    fireEvent.click(container.querySelector('.mock button')!);
    expect(copy).toHaveBeenCalled();
    expect(container.querySelector('.copied')).toBeNull();
    expect(container.querySelector('.empty')?.textContent).toBe('[ui.operations.choose]');
  });

  // EP-002-S01 (FR-206, AC-01, AC-maquette): in the right column, under the card of the API and the mock, the dark card
  // « Pour votre agent IA » says what it copies, then its button copies the context of the operation chosen, and says so.
  it('says that the next pass reads what the contract says of the fields, as long as they wait for it', () => {
    const { queryByText, rerender } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: { ...refunds, awaitsMeanings: true } })} />);
    expect(queryByText('[ui.operations.meaning.unknown]')).not.toBeNull();
    rerender(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds })} />);
    expect(queryByText('[ui.operations.meaning.unknown]')).toBeNull();
  });

  it('offers, in the card for an agent under the mock, to copy the context of the operation chosen, and says once it is copied', () => {
    const copyContext = vi.fn();
    const { container, rerender } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds, copyContext })} />);
    expect([...container.querySelectorAll('aside > .card')].map(card => card.className)).toEqual(['card api', 'card mock', 'card agent']);
    const agent = container.querySelector('aside .card.agent') as Element;
    expect([agent.querySelector('h4')?.textContent, agent.querySelector('.what')?.textContent])
      .toEqual(['[ui.operations.agent.title]', '[ui.operations.agent.text]']);
    fireEvent.click(agent.querySelector('button') as HTMLButtonElement);
    expect(copyContext).toHaveBeenCalled();
    expect(agent.querySelector('button')?.textContent).toBe('[ui.operations.context.copy]');
    expect(agent.querySelector('.copied')).toBeNull();
    rerender(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds, contextCopied: true })} />);
    expect(container.querySelector('aside .card.agent .copied')?.textContent).toBe('[ui.operations.context.copied]');
    rerender(<OperationPageView viewModel={viewModel()} />);
    expect(container.querySelector('.card.agent')).toBeNull();
  });

  it('gives the contract in force from the card of the API, once there is one', () => {
    const { getByRole, queryByRole, rerender } = render(<OperationPageView viewModel={viewModel({ contract: 'http://foundry/contract' })} />);
    const link = getByRole('link', { name: '[ui.api.contract.download]' }) as HTMLAnchorElement;
    expect([link.href, link.dataset.download, link.hasAttribute('download')]).toEqual(['http://foundry/contract', '', true]);
    rerender(<OperationPageView viewModel={viewModel()} />);
    expect(queryByRole('link', { name: '[ui.api.contract.download]' })).toBeNull();
  });

  // EP-001-S08: « Essayer » on the card of the mock opens the panel of the trial, shown under the examples.
  it('opens Microcks in a new tab from the card of the mock, once it has an address there', () => {
    const address = 'https://microcks.acme.internal/#/services/acme-payments:2.3.0?operation=POST%20%2Frefunds';
    const { getByRole, queryByRole, rerender } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds, microcksUrl: address })} trialPanel={null} />);
    const link = getByRole('link', { name: '[ui.operations.openInMicrocks]' }) as HTMLAnchorElement;
    expect([link.href, link.target, link.rel]).toEqual([address, '_blank', 'noopener noreferrer']);
    rerender(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds })} trialPanel={null} />);
    expect(queryByRole('link', { name: '[ui.operations.openInMicrocks]' })).toBeNull();
  });

  it('offers « Essayer » on the card of the mock once the operation has a trial, and shows its panel under the examples once open', () => {
    const openTrial = vi.fn();
    const closed = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds, trial: anOperationTrial(), openTrial })}
      trialPanel={<section className="trial">panel</section>} />);
    const button = closed.getByRole('button', { name: '[ui.operations.try.open]' });
    expect([button.closest('.mock') !== null, button.getAttribute('aria-expanded')]).toEqual([true, 'false']);
    expect(closed.container.querySelector('.trial')).toBeNull();
    fireEvent.click(button);
    expect(openTrial).toHaveBeenCalled();
    cleanup();
    const open = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds, trial: anOperationTrial(), trialOpen: true })}
      trialPanel={<section className="trial">panel</section>} />);
    expect(open.container.querySelector('.examples + .trial')?.textContent).toBe('panel');
  });

  it('offers no « Essayer » when the operation has no trial, Foundry knowing no Microcks', () => {
    const { queryByRole } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds, trial: null })} />);
    expect(queryByRole('button', { name: '[ui.operations.try.open]' })).toBeNull();
  });

  it('says the copy is done, the page « ancienne », and that Foundry knows no mock address', () => {
    const { container, rerender } = render(<OperationPageView viewModel={viewModel({
      copied: true, cardFacts: [{ key: 'updated', term: 'Mise à jour', detail: 'vérifié le 2026-12-01 10:40 · ancienne', stale: true }]
    })} />);
    expect(container.querySelector('.copied')?.textContent).toBe('[ui.operations.copied]');
    expect(container.querySelector('.card.api .updated')?.className).toBe('updated stale');
    rerender(<OperationPageView viewModel={viewModel({ mockUrl: null })} />);
    expect(container.querySelector('.mock button')).toBeNull();
    expect(container.querySelector('.mock .none')?.textContent).toBe('[ui.operations.noMock]');
  });

  // EP-001-S11 (AC-01, AC-03, AC-04, AC-05, AC-06): the operations observed on the card, the traffic of the operation
  // dated, « ancienne » in the colour of the stale date, and each field in how many calls it appears; never an alert.
  it('shows the operations observed on the card and, for each field of refunds.create, the calls it appears in, 0 included, never as an alert', () => {
    const observed = {
      ...refunds,
      rows: [
        { ...refunds.rows[0]!, seen: 'non compté' },
        { ...refunds.rows[1]!, seen: '0 sur 1 284 appels' }],
      traffic: '1 284 appels observés · comptes du 2026-12-09 08:30 · vu il y a 2 h',
      seenColumn: true
    };
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: observed })} />);
    expect(container.querySelector('.operation .traffic')?.textContent).toBe('1 284 appels observés · comptes du 2026-12-09 08:30 · vu il y a 2 h');
    expect([...container.querySelectorAll('.operation thead th')].map(cell => cell.textContent))
      .toEqual(['[ui.operations.field]', '[ui.operations.type]', '[ui.operations.rule]', '[ui.operations.traffic.column]']);
    expect([...container.querySelectorAll('.operation td.seen')].map(cell => cell.textContent)).toEqual(['non compté', '0 sur 1 284 appels']);
    expect(container.querySelector('.operation [role="alert"], .operation .error, .traffic.stale')).toBeNull();
  });

  it('shows the traffic of an operation nobody called with no column of counts, and « ancienne » counts as the stale date', () => {
    const notObserved = { ...refunds, traffic: 'opération non observée · comptes du 2026-12-09 08:30 · vu il y a 2 h' };
    const { container, rerender } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.cancel', operation: notObserved })} />);
    expect(container.querySelector('.operation .traffic')?.className).toBe('traffic');
    expect(container.querySelectorAll('.operation thead th')).toHaveLength(3);
    expect(container.querySelector('.operation td.seen')).toBeNull();
    rerender(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: { ...refunds, traffic: 'comptes du 2026-12-01 09:10 · ancienne', trafficStale: true },
      cardFacts: [{ key: 'traffic', term: 'Trafic', detail: '12 opérations observées sur 14', stale: true }] })} />);
    expect([container.querySelector('aside .card.api .traffic')?.className, container.querySelector('.operation .traffic')?.className]).toEqual(['traffic stale', 'traffic stale']);
  });

  // EP-003-S01 (AC-01, AC-03, AC-05): the services seen calling the operation, then the calls of no named caller, or
  // « aucun consommateur vu dans le trafic », dated, never an alert.
  it('lists the services seen calling refunds.create, then the calls of no named caller, dated, never as an alert', () => {
    const consumers = { lines: ['checkout-service · 1 284 appels', 'appelant non identifié · 40 appels'], seen: 'vu le 2026-12-09 à 10:20', stale: false };
    const { container, rerender } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: { ...refunds, consumers } })} />);
    expect(container.querySelector('.operation .consumers h4')?.textContent).toBe('[ui.operations.consumers.title]');
    expect([...container.querySelectorAll('.operation .consumers li')].map(item => item.textContent))
      .toEqual(['checkout-service · 1 284 appels', 'appelant non identifié · 40 appels']);
    expect(container.querySelector('.operation .consumers .seen')?.textContent).toBe('vu le 2026-12-09 à 10:20');
    expect(container.querySelector('.operation [role="alert"], .operation .error, .consumers .stale')).toBeNull();
    rerender(<OperationPageView viewModel={viewModel({ chosen: 'refunds.cancel', operation: { ...refunds,
      consumers: { lines: ['aucun consommateur vu dans le trafic'], seen: 'vu le 2026-12-01 à 09:10 · ancienne', stale: true } } })} />);
    expect([...container.querySelectorAll('.operation .consumers li')].map(item => item.textContent)).toEqual(['aucun consommateur vu dans le trafic']);
    expect(container.querySelector('.operation .consumers .seen')?.className).toBe('seen stale');
    rerender(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds })} />);
    expect(container.querySelector('.operation .consumers')).toBeNull();
  });

  it('lists the operations by group under the name of the API, each by its verb and path, and opens the one chosen', () => {
    const choose = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ choose })} />);
    expect(container.querySelector('.sidebar > header')?.textContent).toBe('acme-paymentspayments-team · version 2.3.0');
    expect([...container.querySelectorAll('.sidebar h3')].map(group => group.textContent)).toEqual(['remboursements', 'Sans groupe']);
    expect([...container.querySelectorAll('.sidebar li button')].map(entry => [entry.querySelector('.verb')?.className, entry.textContent, entry.getAttribute('title')]))
      .toEqual([['verb post', 'POST /refunds', 'refunds.create'], ['verb get', 'GET /health', 'GET /health']]);
    fireEvent.click(container.querySelector('.sidebar li button')!);
    expect(choose).toHaveBeenCalledWith('refunds.create');
  });

  it('shows the fields of the operation chosen under « Champ », « Type », « Règle », a parameter with its place', () => {
    const backToApi = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds, backToApi })} />);
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.operations.catalogue] › acme-payments › remboursements');
    expect(container.querySelector('.sidebar li button')?.getAttribute('aria-current')).toBe('page');
    expect([...container.querySelectorAll('.operation thead th')].map(cell => cell.textContent))
      .toEqual(['[ui.operations.field]', '[ui.operations.type]', '[ui.operations.rule]']);
    expect([...container.querySelectorAll('.operation tbody tr')].map(row => [...row.children].map(cell => cell.textContent)))
      .toEqual([['paymentIdchemin', 'chaîne', 'requis'], ['amount', 'entier en centimes', 'requis · de 1 à 99 999 999']]);
    expect(container.querySelector('.page > header.title h3')?.textContent).toBe('POST /refunds');
    expect(container.querySelector('.page > header.title .verb.post')?.textContent).toBe('POST');
    expect(container.querySelector('.page > header.title .name')?.textContent).toBe('refunds.create');
    expect(container.querySelector('.operation .fields h4')?.textContent).toBe('[ui.operations.fields.title]');
    expect(container.querySelector('.empty')).toBeNull();
    fireEvent.click(container.querySelectorAll('nav.crumbs button')[1]!);
    expect(backToApi).toHaveBeenCalled();
  });

  // EP-001-S23 (AC-02, AC-03): the card of the fields carries the dated divergences of the operation, never a verdict, and a
  // field the version in force added carries that version.
  it('heads the fields with the dated divergences of the operation, and marks a field the version in force added with its version', () => {
    const added = { ...refunds, rows: [refunds.rows[0]!, { ...refunds.rows[1]!, added: 'v3.0.0' }], divergences: '1 écart cassant · 0 non cassant · vérifié il y a 40 min' };
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: added })} />);
    expect(container.querySelector('.operation .fields header p.divergences')?.textContent).toBe('1 écart cassant · 0 non cassant · vérifié il y a 40 min');
    expect([...container.querySelectorAll('.operation tbody th')].map(cell => cell.querySelector('.added')?.textContent ?? null)).toEqual([null, 'v3.0.0']);
    expect(container.querySelector('.operation .fields')?.textContent).not.toMatch(/conforme/i);
  });

  // EP-001-S07 (AC-03, AC-04), EP-001-S22: the examples reviewed and delivered by tabs, the one shown with its facts in chips
  // (its kind, technique, provenance, standing and reviewer); apart, those the team's rule accepted, « non relu », without a
  // reviewer; never « vérifié ».
  it('shows the examples reviewed and delivered by tabs, then apart those of the automatic rule, never « vérifié »', () => {
    const tabs = { tabs: reviewedExamples.reviewed, more: 0, shown: reviewedExamples.reviewed[1] ?? null };
    render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: { ...refunds, examples: reviewedExamples }, exampleTabs: tabs })} />);
    const section = screen.getByRole('heading', { name: '[ui.operations.examples]' }).closest('section') as HTMLElement;
    expect(within(section).getAllByRole('tab').map(tab => [tab.textContent, tab.getAttribute('aria-selected')])).toEqual([
      ['remboursement-total', 'false'], ['montant-superieur-au-paiement · 422', 'true']]);
    expect(within(section).getByRole('list', { name: '[ui.operations.examples.facts montant-superieur-au-paiement]' }).textContent)
      .toBe('erreur 422technique : Erreurs déclaréesprovenance : techniquerelu et livrérelu par Inès Garnier le 2026-12-08');
    expect(within(section).getByText('[ui.operations.examples.noExchange]')).toBeTruthy();
    expect(within(section).getByRole('heading', { name: '[ui.operations.examples.automaticTitle]' })).toBeTruthy();
    expect([...section.querySelectorAll('ul.automatic li')].map(item => [...item.children].map(part => part.textContent))).toEqual([
      ['remboursement-partiel', 'nominal', 'technique : Nominal', 'provenance : dictionnaire', 'accepté par la règle automatique, non relu', 'livré le 2026-12-10']]);
    expect(section.textContent).not.toMatch(/vérifié/);
  });

  // EP-001-S22 (AC-01): the request and the response of the example shown side by side, as written; a tab chosen, by a click
  // or the arrows, shows another; « +2 » opens the others.
  it('shows the request and the response of the example shown, and opens another tab or the others', () => {
    const showExample = vi.fn();
    const showAllExamples = vi.fn();
    const partial = { ...reviewedExamples.reviewed[0]!, tab: 'remboursement-partiel', exchange: {
      requestTitle: 'Requête', request: '{ "amount": 25.00 }', responseTitle: 'Réponse · 201', response: '{ "refundId": "rf_7HK2Qa" }' } };
    const second = reviewedExamples.reviewed[1]!;
    render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: { ...refunds, examples: { ...reviewedExamples, reviewed: [partial, second] } },
      exampleTabs: { tabs: [partial, second], more: 2, shown: partial }, showExample, showAllExamples })} />);
    const panel = screen.getByRole('tabpanel', { name: 'remboursement-partiel' });
    expect([...panel.querySelectorAll('figure')].map(figure => [figure.querySelector('figcaption')?.textContent, figure.querySelector('pre')?.textContent])).toEqual([
      ['Requête', '{ "amount": 25.00 }'], ['Réponse · 201', '{ "refundId": "rf_7HK2Qa" }']]);
    fireEvent.click(screen.getByRole('tab', { name: 'montant-superieur-au-paiement · 422' }));
    expect(showExample).toHaveBeenLastCalledWith('montant-superieur-au-paiement');
    fireEvent.keyDown(screen.getByRole('tab', { name: 'remboursement-partiel' }), { key: 'ArrowLeft' });
    expect(showExample).toHaveBeenLastCalledWith('montant-superieur-au-paiement');
    fireEvent.click(screen.getByRole('button', { name: '[ui.operations.examples.moreLabel 2]' }));
    expect(showAllExamples).toHaveBeenCalled();
  });

  // EP-001-S13 (AC-01, AC-maquette-2): titled « Exemples vérifiés » with « 2 exemples · chacun rejoué dans Microcks » once
  // every reviewed example is verified, the one shown with the badge « ✓ Rejoué dans Microcks », « vérifié », and the day
  // of its last test, besides its technique, provenance and reviewer.
  it('titles the examples « Exemples vérifiés » once all are verified, the one shown with its badge and the day it was replayed', () => {
    const tabs = { tabs: verifiedExamples.reviewed, more: 0, shown: verifiedExamples.reviewed[0] ?? null };
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: { ...refunds, examples: verifiedExamples }, exampleTabs: tabs })} />);
    const section = container.querySelector('.operation section.examples');
    expect([section?.querySelector('h4')?.textContent, section?.querySelector('h4 + .subtitle')?.textContent])
      .toEqual(['Exemples vérifiés', '2 exemples · chacun rejoué dans Microcks']);
    expect(within(screen.getByRole('tablist', { name: '[ui.operations.examples.tabs refunds.create]' })).getAllByRole('tab').map(tab => tab.textContent)).toEqual(['refund-25-eur', 'refund-full']);
    expect(within(screen.getByRole('list', { name: '[ui.operations.examples.facts refund-25-eur]' })).getAllByRole('listitem').map(item => item.textContent)).toEqual(
      ['✓ Rejoué dans Microcks', 'nominal', 'technique : Nominal', 'provenance : dictionnaire', 'vérifié', 'Rejoué dans Microcks le 2026-12-08', 'relu par Inès le 2026-12-02']);
  });

  it('says an operation has no example reviewed and delivered, and shows no part of the automatic rule without one', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds })} />);
    expect(container.querySelector('.operation .no-example')?.textContent).toBe('[ui.operations.examples.none]');
    expect(container.querySelector('.operation section.examples ul')).toBeNull();
    expect(container.querySelector('.operation section.examples h5')).toBeNull();
  });

  it('says an operation has no field, and names an operation without id by its verb and path alone', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'GET /health', operation: { name: 'GET /health', key: 'GET /health', verb: 'GET', path: '/health', group: null, description: null, rows: [], access: null, mockSkipsAccess: false, awaitsMeanings: false, answers: null, examples: { title: '[ui.operations.examples]', subtitle: null, reviewed: [], automatic: [] }, traffic: null, trafficStale: false, seenColumn: false, consumers: null, divergences: 'pas de trafic observé' } })} />);
    expect(container.querySelector('.operation .empty')?.textContent).toBe('[ui.operations.noField]');
    expect(container.querySelector('header.title .name')).toBeNull();
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.operations.catalogue] › acme-payments');
  });

  it('says the version in force no longer holds the operation, with the way back to the page of the API', () => {
    const backToApi = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.cancel', notFound: 'Opération introuvable dans la version en vigueur', backToApi })} />);
    expect(container.querySelector('.not-found')?.textContent).toBe('Opération introuvable dans la version en vigueur · [ui.operations.backToApi acme-payments]');
    expect(container.querySelector('.operation')).toBeNull();
    fireEvent.click(container.querySelector('.not-found button')!);
    expect(backToApi).toHaveBeenCalled();
  });

  it('says that no operation is described yet, and goes back to the catalogue', () => {
    const back = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ groups: [], back })} />);
    expect(container.querySelector('.empty')?.textContent).toBe('[ui.operations.none]');
    fireEvent.click(container.querySelector('nav.crumbs button')!);
    expect(back).toHaveBeenCalled();
  });

  it('shows nothing of the card before Foundry answers', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ card: null, cardFacts: [], mockUrl: null, groups: [] })} />);
    expect([...container.querySelectorAll('.card p, .card dl, .card.mock, .sidebar > header p.line, .empty')]).toEqual([]);
  });

  // EP-001-S24 (AC-01): the header of the API, then its tabs, the one chosen selected; the arrows move between them.
  it('heads the page with the name of the API, its protocol, its team and its version, then its tabs', () => {
    const chooseTab = vi.fn();
    render(<OperationPageView viewModel={viewModel({ chooseTab })} changesPanel={<p>changes</p>} />);
    expect(screen.getByRole('heading', { level: 2, name: 'acme-payments' })).toBeTruthy();
    const header = screen.getByRole('heading', { level: 2, name: 'acme-payments' }).parentElement as HTMLElement;
    expect(['REST', 'payments-team', 'v2.3.0'].map(text => within(header).getByText(text).tagName)).toEqual(['SPAN', 'SPAN', 'SPAN']);
    expect(screen.getByRole('tablist', { name: '[ui.api.tabs acme-payments]' })).toBeTruthy();
    const current = screen.getByRole('tab', { name: 'Opérations' });
    expect(screen.getAllByRole('tab').map(tab => [tab.textContent, tab.getAttribute('aria-selected')])).toEqual([
      ['Opérations', 'true'], ['Exemples', 'false'], ['Qualité', 'false']
    ]);
    expect(screen.getByRole('tabpanel', { name: 'Opérations' })).toBeTruthy();
    fireEvent.click(screen.getByRole('tab', { name: 'Qualité' }));
    expect(chooseTab).toHaveBeenLastCalledWith('quality');
    fireEvent.keyDown(current, { key: 'ArrowRight' });
    expect(chooseTab).toHaveBeenLastCalledWith('examples');
    fireEvent.keyDown(current, { key: 'ArrowLeft' });
    expect(chooseTab).toHaveBeenLastCalledWith('quality');
    fireEvent.keyDown(current, { key: 'End' });
    expect(chooseTab).toHaveBeenLastCalledWith('quality');
    fireEvent.keyDown(current, { key: 'Home' });
    expect(chooseTab).toHaveBeenLastCalledWith('operations');
    const calls = chooseTab.mock.calls.length;
    fireEvent.keyDown(current, { key: 'Enter' });
    expect(chooseTab).toHaveBeenCalledTimes(calls);
  });

  it('moves from the tab that has the focus, not from the tab shown', () => {
    const chooseTab = vi.fn();
    render(<OperationPageView viewModel={viewModel({ chooseTab })} />);
    fireEvent.keyDown(screen.getByRole('tab', { name: 'Exemples' }), { key: 'ArrowRight' });
    expect(chooseTab).toHaveBeenLastCalledWith('quality');
    expect(document.activeElement).toBe(screen.getByRole('tab', { name: 'Qualité' }));
  });

  it('shows the changes app/ builds under « Changements »', () => {
    render(<OperationPageView viewModel={viewModel({ tab: 'changes', tabs: [{ key: 'changes', label: 'Changements' }] })} changesPanel={<p>changes of acme-payments</p>} />);
    expect(screen.getByRole('tabpanel', { name: 'Changements' }).textContent).toBe('changes of acme-payments');
  });

  it('shows the SDK app/ builds under « SDK » (EP-004-S02)', () => {
    render(<OperationPageView viewModel={viewModel({ tab: 'sdk', tabs: [{ key: 'sdk', label: 'SDK' }] })} sdkPanel={<p>sdk of acme-payments</p>} changesPanel={<p>changes</p>} />);
    expect(screen.getByRole('tabpanel', { name: 'SDK' }).textContent).toBe('sdk of acme-payments');
  });

  it('shows the openings app/ builds under « Partenaires » (FR-601)', () => {
    render(<OperationPageView viewModel={viewModel({ tab: 'partners', tabs: [{ key: 'partners', label: 'Partenaires' }] })} partnersPanel={<p>partners of acme-payments</p>} sdkPanel={<p>sdk</p>} />);
    expect(screen.getByRole('tabpanel', { name: 'Partenaires' }).textContent).toBe('partners of acme-payments');
  });

  it('shows the visibility app/ builds beside the name of the API, whatever the tab (A5.2)', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ tab: 'sdk', tabs: [{ key: 'sdk', label: 'SDK' }] })} visibilityPanel={<p>Visibilité : Interne</p>} />);
    expect(container.querySelector('header.api-header')?.textContent).toContain('Visibilité : Interne');
    expect(screen.getByRole('tabpanel', { name: 'SDK' }).textContent).not.toContain('Visibilité');
  });

  it('shows the recette address app/ builds among the operations of the API, once its card is read, and in no other tab (FR-502)', () => {
    const operations = render(<OperationPageView viewModel={viewModel()} recettePanel={<p>recette of acme-payments</p>} />);
    expect(screen.getByText('recette of acme-payments')).toBeTruthy();
    operations.rerender(<OperationPageView viewModel={viewModel({ card: null })} recettePanel={<p>recette of acme-payments</p>} />);
    expect(screen.queryByText('recette of acme-payments')).toBeNull();
    operations.rerender(<OperationPageView viewModel={viewModel({ tab: 'sdk', tabs: [{ key: 'sdk', label: 'SDK' }] })} recettePanel={<p>recette of acme-payments</p>} />);
    expect(screen.queryByText('recette of acme-payments')).toBeNull();
  });

  // EP-001-S24 (AC-04, Q4): an operation Événements is listed by its direction and its channel.
  it('lists an operation Événements by its direction and its channel', () => {
    render(<OperationPageView viewModel={viewModel({ groups: [{ name: 'Événements', operations: [
      { operation: 'SUBSCRIBE orders/created', key: 'SUBSCRIBE orders/created', group: null, verb: 'SUB', path: 'orders/created', event: true }
    ] }] })} />);
    const menu = screen.getByRole('navigation', { name: '[ui.operations.of acme-payments]' });
    expect(menu.textContent).toContain('SUB orders/created');
    expect(within(menu).getByRole('button', { name: 'SUB orders/created' })).toBeTruthy();
  });

  // EP-001-S24 (AC-02): « Exemples » groups the examples of every operation, with the same lines as the page of an operation.
  it('shows under « Exemples » the examples of each operation, titled by its verb and its path', () => {
    render(<OperationPageView viewModel={viewModel({ tab: 'examples', examples: [
      { key: 'POST /refunds', operation: 'refunds.create', verb: 'POST', path: '/refunds', ...reviewedExamples },
      { key: 'GET /health', operation: 'GET /health', verb: 'GET', path: '/health', title: '[ui.operations.examples]', subtitle: '1 sur 2 vérifiés',
        reviewed: [], automatic: [] }
    ] })} />);
    const refunds = screen.getByRole('region', { name: /\/refunds.*refunds\.create/ });
    expect(within(refunds).getAllByRole('listitem').map(item => item.textContent?.split('nominal')[0]?.split('erreur')[0]))
      .toEqual(['remboursement-total', 'montant-superieur-au-paiement', 'remboursement-partiel']);
    expect(screen.getByRole('heading', { name: '[ui.operations.examples.automaticTitle]' })).toBeTruthy();
    expect(screen.getByRole('region', { name: /\/health/ }).textContent).toContain('1 sur 2 vérifiés');
  });

  it('says the API has no example delivered yet', () => {
    render(<OperationPageView viewModel={viewModel({ tab: 'examples' })} />);
    expect(screen.getByText('[ui.api.examples.none]')).toBeTruthy();
  });

  // EP-001-S24 (AC-03, Q1): « Qualité » shows the dated summary of the audit, its detail left to the owner team, and the
  // divergences of the API, then those of each operation; never a score nor a verdict.
  it('shows under « Qualité » the dated audit and the divergences of each operation', () => {
    render(<OperationPageView viewModel={viewModel({ tab: 'quality', quality: {
      audit: 'audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20',
      divergences: '1 écart cassant · 2 non cassants, dont 1 accepté · vérifié il y a 40 min',
      observed: true,
      operations: [{ key: 'POST /refunds', operation: 'refunds.create', verb: 'POST', path: '/refunds', breaking: '1', nonBreaking: '0', accepted: '0' }]
    } })} />);
    expect(screen.getByRole('region', { name: '[ui.api.quality.audit]' }).textContent)
      .toBe('[ui.api.quality.audit]audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20[ui.api.quality.auditPrivate]');
    const rows = within(screen.getByRole('table')).getAllByRole('row');
    const cells = (row: HTMLElement) => [...within(row).queryAllByRole('columnheader'), ...within(row).queryAllByRole('rowheader'), ...within(row).queryAllByRole('cell')];
    expect(rows.map(row => cells(row).map(cell => cell.textContent))).toEqual([
      ['[ui.api.quality.operation]', '[ui.api.quality.breaking]', '[ui.api.quality.nonBreaking]', '[ui.api.quality.accepted]'],
      ['POST /refunds', '1', '0', '0']
    ]);
    expect(screen.queryByText('[ui.api.quality.noOperation]')).toBeNull();
  });

  it('says no operation diverges once traffic was observed, and shows nothing before Foundry answers', () => {
    const { rerender } = render(<OperationPageView viewModel={viewModel({ tab: 'quality', quality: {
      audit: 'pas encore audité', divergences: '0 écart contrat / trafic', observed: true, operations: [] } })} />);
    expect(screen.getByText('[ui.api.quality.noOperation]')).toBeTruthy();
    expect(screen.queryByRole('table')).toBeNull();
    rerender(<OperationPageView viewModel={viewModel({ tab: 'quality', quality: {
      audit: 'pas encore audité', divergences: 'pas de trafic observé', observed: false, operations: [] } })} />);
    expect(screen.queryByText('[ui.api.quality.noOperation]')).toBeNull();
    rerender(<OperationPageView viewModel={viewModel({ tab: 'quality' })} />);
    expect(screen.getByRole('tabpanel').textContent).toBe('');
  });

  // A4.2 (AC-02): the header, that it has no owner and when it was imported; neither tab, panel nor visibility.
  it('shows neither tab nor action on the page of an API without owner, only when it was imported', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ name: 'api-stock', unowned: 'importée le 2026-12-10 à 10:00',
      header: { protocol: 'REST', protocolKey: 'rest', owner: 'Sans propriétaire', version: 'v1.4.0' } })} visibilityPanel={<p>visibilité</p>} changesPanel={<p>changements</p>} />);
    expect(screen.getByRole('heading', { level: 3, name: '[ui.operations.unowned]' })).toBeTruthy();
    expect([...container.querySelectorAll('.identity > *')].map(shown => shown.textContent)).toEqual(['api-stock', 'REST', 'Sans propriétaire', 'v1.4.0']);
    expect([...container.querySelectorAll('.unowned-api p')].map(shown => shown.textContent)).toEqual(['[ui.operations.unowned.hint]', 'importée le 2026-12-10 à 10:00']);
    expect(screen.queryByRole('tablist')).toBeNull();
    expect(screen.queryByRole('tabpanel')).toBeNull();
    expect(screen.queryByText(/visibilité|changements/)).toBeNull();
    expect(screen.getAllByRole('button').map(button => button.textContent)).toEqual(['[ui.operations.catalogue]']);
  });

  // A4.4: the claim is drawn once the page knows whether a team owns the API, in the card that says it has none.
  it('shows the claim of an API once its owner is known, in the card of one without owner', () => {
    const claimPanels = { ownerless: <p>à revendiquer</p>, owned: <p>validée</p> };
    const { container, rerender } = render(<OperationPageView viewModel={viewModel({ header: null })} claimPanels={claimPanels} />);
    expect(screen.queryByText(/revendiquer|validée/)).toBeNull();
    rerender(<OperationPageView viewModel={viewModel()} claimPanels={claimPanels} />);
    expect(screen.getByText('validée')).toBeTruthy();
    rerender(<OperationPageView viewModel={viewModel({ unowned: 'importée' })} claimPanels={claimPanels} />);
    expect(container.querySelector('.unowned-api')?.textContent).toContain('à revendiquer');
  });

  it('shows the visibility of an API once its owner is known', () => {
    const { rerender } = render(<OperationPageView viewModel={viewModel({ header: null })} visibilityPanel={<p>visibilité</p>} />);
    expect(screen.queryByText('visibilité')).toBeNull();
    rerender(<OperationPageView viewModel={viewModel()} visibilityPanel={<p>visibilité</p>} />);
    expect(screen.getByText('visibilité')).toBeTruthy();
  });
});
