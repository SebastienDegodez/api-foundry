import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { anOperationTrial } from '../../../testing/fakeFoundryApi';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { OperationPageView } from './OperationPageView';

afterEach(cleanup);

const viewModel = (overrides: Partial<OperationPageViewModel> = {}): OperationPageViewModel => ({
  label: (key, ...parameters) => `[${[key, ...parameters].join(' ')}]`,
  name: 'acme-payments',
  card: 'payments-team · version 2.3.0',
  verified: 'vérifié le 2026-12-09 10:40',
  stale: false,
  traffic: null,
  trafficStale: false,
  mockUrl: 'https://microcks.acme.internal/rest/acme-payments/2.3.0',
  copied: false,
  contextCopied: false,
  trial: null,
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
  openTrial: vi.fn(),
  closeTrial: vi.fn(),
  back: vi.fn(),
  ...overrides
});

const refunds = {
  name: 'refunds.create', key: 'POST /refunds', verb: 'POST', path: '/refunds', group: 'remboursements', rows: [
    { key: 'path paymentId', name: 'paymentId', place: 'chemin', type: 'chaîne', rule: 'requis', seen: null },
    { key: 'body amount', name: 'amount', place: null, type: 'entier en centimes', rule: 'requis · de 1 à 99 999 999', seen: null }
  ],
  examples: { title: '[ui.operations.examples]', subtitle: null, reviewed: [], automatic: [] },
  traffic: null,
  trafficStale: false,
  seenColumn: false,
  consumers: null,
  description: null
};

const plain = { verified: false, badge: null, replayed: null };

const reviewedExamples = {
  title: '[ui.operations.examples]',
  subtitle: null,
  reviewed: [
    { key: 'remboursement-total', name: 'remboursement-total', kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire',
      standing: 'relu et livré', by: 'relu par Inès Garnier le 2026-12-08', ...plain },
    { key: 'montant-superieur-au-paiement', name: 'montant-superieur-au-paiement', kind: 'erreur 422', technique: 'technique : Erreurs déclarées',
      provenance: 'provenance : technique', standing: 'relu et livré', by: 'relu par Inès Garnier le 2026-12-08', ...plain }],
  automatic: [
    { key: 'remboursement-partiel', name: 'remboursement-partiel', kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire',
      standing: 'accepté par la règle automatique, non relu', by: 'livré le 2026-12-10', ...plain }]
};

// EP-001-S13: every reviewed example of the operation verified, as the ViewModel writes them.
const verifiedExamples = {
  title: 'Exemples vérifiés',
  subtitle: '2 exemples · chacun rejoué dans Microcks',
  reviewed: ['refund-25-eur', 'refund-full'].map(name => ({
    key: name, name, kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire', standing: 'vérifié',
    by: 'relu par Inès le 2026-12-02', verified: true, badge: '✓ Rejoué dans Microcks', replayed: 'Rejoué dans Microcks le 2026-12-08' })),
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

  it('shows on the right the card of the API with the date of the last pass, then the address of its mock to copy', () => {
    const copy = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ copy })} />);
    expect(container.querySelector('aside .card.api #operations-title')?.textContent).toBe('acme-payments');
    expect(container.querySelector('aside .card.api h4')?.textContent).toBe('[ui.operations.card.title]');
    expect([...container.querySelectorAll('aside .card.api p')].map(line => line.textContent))
      .toEqual(['payments-team · version 2.3.0', 'vérifié le 2026-12-09 10:40']);
    expect(container.querySelector('aside .card.mock h4')?.textContent).toBe('[ui.operations.mock]');
    expect(container.querySelector('aside .card.mock code')?.textContent).toBe('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    fireEvent.click(container.querySelector('.mock button')!);
    expect(copy).toHaveBeenCalled();
    expect(container.querySelector('.copied')).toBeNull();
    expect(container.querySelector('.empty')?.textContent).toBe('[ui.operations.choose]');
  });

  // EP-002-S01 (FR-206, AC-01, AC-maquette): in the right column, under the card of the API and the mock, the dark card
  // « Pour votre agent IA » says what it copies, then its button copies the context of the operation chosen, and says so.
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

  // EP-001-S08: « Essayer » on the card of the mock opens the panel of the trial, shown under the examples.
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
    const { container, rerender } = render(<OperationPageView viewModel={viewModel({ copied: true, stale: true })} />);
    expect(container.querySelector('.copied')?.textContent).toBe('[ui.operations.copied]');
    expect(container.querySelector('.verified')?.className).toBe('verified stale');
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
    const { container } = render(<OperationPageView viewModel={viewModel({
      chosen: 'refunds.create', operation: observed, traffic: '12 opérations observées sur 14 · comptes du 2026-12-09 08:30 · vu il y a 2 h'
    })} />);
    expect(container.querySelector('aside .card.api .traffic')?.textContent).toBe('12 opérations observées sur 14 · comptes du 2026-12-09 08:30 · vu il y a 2 h');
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
      traffic: '12 opérations observées sur 14', trafficStale: true })} />);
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

  // EP-001-S07 (AC-03, AC-04): the examples reviewed and delivered, nominal and error with their technique, provenance and
  // reviewer, each « relu et livré »; apart, those the team's rule accepted, « non relu », without a reviewer; never « vérifié ».
  it('shows the examples reviewed and delivered of the operation, then apart those of the automatic rule, never « vérifié »', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: { ...refunds, examples: reviewedExamples } })} />);
    const section = container.querySelector('.operation section.examples');
    expect(section?.querySelector('h4')?.textContent).toBe('[ui.operations.examples]');
    expect([...section!.querySelectorAll('ul.reviewed li')].map(item => [...item.children].map(part => part.textContent))).toEqual([
      ['remboursement-total', 'nominal', 'technique : Nominal', 'provenance : dictionnaire', 'relu et livré', 'relu par Inès Garnier le 2026-12-08'],
      ['montant-superieur-au-paiement', 'erreur 422', 'technique : Erreurs déclarées', 'provenance : technique', 'relu et livré', 'relu par Inès Garnier le 2026-12-08']]);
    expect(section?.querySelector('h5')?.textContent).toBe('[ui.operations.examples.automaticTitle]');
    expect([...section!.querySelectorAll('ul.automatic li')].map(item => [...item.children].map(part => part.textContent))).toEqual([
      ['remboursement-partiel', 'nominal', 'technique : Nominal', 'provenance : dictionnaire', 'accepté par la règle automatique, non relu', 'livré le 2026-12-10']]);
    expect(section?.querySelector('.no-example')).toBeNull();
    expect(section?.querySelector('.subtitle')).toBeNull();
    expect(section?.textContent).not.toMatch(/vérifié/);
  });

  // EP-001-S13 (AC-01, AC-maquette-2): titled « Exemples vérifiés » with « 2 exemples · chacun rejoué dans Microcks » once
  // every reviewed example is verified, each with the badge « ✓ Rejoué dans Microcks » by its name, « vérifié », and the day
  // of its last test, besides its technique, provenance and reviewer.
  it('titles the examples « Exemples vérifiés » once all are verified, each with its badge and the day it was replayed', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: { ...refunds, examples: verifiedExamples } })} />);
    const section = container.querySelector('.operation section.examples');
    expect([section?.querySelector('h4')?.textContent, section?.querySelector('h4 + .subtitle')?.textContent])
      .toEqual(['Exemples vérifiés', '2 exemples · chacun rejoué dans Microcks']);
    expect([...section!.querySelectorAll('ul.reviewed li')].map(item => [...item.children].map(part => part.textContent))).toEqual(
      ['refund-25-eur', 'refund-full'].map(name =>
        [name, '✓ Rejoué dans Microcks', 'nominal', 'technique : Nominal', 'provenance : dictionnaire', 'vérifié', 'Rejoué dans Microcks le 2026-12-08', 'relu par Inès le 2026-12-02']));
    expect(section?.querySelectorAll('li.verified .badge')).toHaveLength(2);
  });

  it('says an operation has no example reviewed and delivered, and shows no part of the automatic rule without one', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds })} />);
    expect(container.querySelector('.operation .no-example')?.textContent).toBe('[ui.operations.examples.none]');
    expect(container.querySelector('.operation section.examples ul')).toBeNull();
    expect(container.querySelector('.operation section.examples h5')).toBeNull();
  });

  it('says an operation has no field, and names an operation without id by its verb and path alone', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'GET /health', operation: { name: 'GET /health', key: 'GET /health', verb: 'GET', path: '/health', group: null, description: null, rows: [], examples: { title: '[ui.operations.examples]', subtitle: null, reviewed: [], automatic: [] }, traffic: null, trafficStale: false, seenColumn: false, consumers: null } })} />);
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
    const { container } = render(<OperationPageView viewModel={viewModel({ card: null, verified: null, mockUrl: null, groups: [] })} />);
    expect([...container.querySelectorAll('.card p, .card.mock, .sidebar > header p.line, .empty')]).toEqual([]);
  });
});
