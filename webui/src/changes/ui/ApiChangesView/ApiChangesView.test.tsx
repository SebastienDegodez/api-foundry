import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiChangesViewModel } from '../useApiChangesViewModel/useApiChangesViewModel';
import { ApiChangesView } from './ApiChangesView';

const comparison = {
  key: 'acme/payments-contracts 42',
  versions: 'v2.4.1 → v3.0.0',
  merged: false,
  stateText: 'proposée par la pull request n°42 de acme/payments-contracts',
  address: 'https://github.com/acme/payments-contracts/pull/42',
  compared: 'comparée le 2026-12-09 à 09:50',
  note: null,
  notCompared: [],
  operations: [
    { key: 'POST /refunds', operation: 'refunds.create', path: 'POST /refunds', direction: null, rows: [
      { key: '0', text: 'champ reason retiré de la réponse', verdict: 'breaking', label: 'cassant', guide: null, unpublished: null },
      { key: '1', text: 'champ facultatif metadata ajouté à la requête', verdict: 'compatible', label: 'compatible', guide: null, unpublished: null }],
      consumers: 'billing-service, checkout-service', seen: true, samples: '5 échantillons de trafic · 1 240 appels représentés · le 2026-12-09',
      impact: '17 exemples sur 61 échouent · 2026-12-11 10:42' },
    { key: 'GET /refunds/{id}', operation: 'refunds.get', path: 'GET /refunds/{id}', direction: null, rows: [
      { key: '0', text: 'PARTIALLY_REFUNDED ajoutée à l\'énumération status de la réponse', verdict: 'risky', label: 'risqué pour les clients', guide: null, unpublished: null }],
      consumers: 'aucun consommateur vu dans le trafic', seen: false, samples: 'pas de trafic observé', impact: 'compatible · 2026-12-11 10:42' }
  ],
  replay: null,
  migration: null
};

const replay = {
  opened: 'PR de rejeu ouverte le 2026-12-10', address: 'https://github.com/acme/payments-contracts/pull/101',
  examples: '61 exemples, pas encore importés', imported: false, withdrawn: null
};

const viewModel = (overrides: Partial<ApiChangesViewModel> = {}): ApiChangesViewModel => ({
  label: key => `[${key}]`,
  name: 'acme-payments',
  comparisons: [comparison],
  empty: null,
  scope: null,
  operationHead: '[ui.changes.operation]',
  impactHead: '[ui.changes.impact.column]',
  verification: null,
  contextUrl: 'http://foundry/api/portal/apis/acme-payments/changes.md',
  subscription: null,
  chosen: '',
  choose: vi.fn(),
  declare: vi.fn(),
  withdraw: vi.fn(),
  busy: false,
  copy: vi.fn(),
  copied: null,
  back: vi.fn(),
  ...overrides
});

const subscription = {
  mine: [{ key: 'refunds.create', operation: 'refunds.create', text: 'refunds.create · déclaré le 2026-12-10',
    withdraw: 'Retirer l\'abonnement — refunds.create · déclaré le 2026-12-10' }],
  choices: [{ value: '', operation: null, label: 'toute l\'API' }, { value: 'refunds.get', operation: 'refunds.get', label: 'refunds.get' }]
};

const BEFORE = 'if (order.Status == OrderStatus.PENDING) ShowSpinner();';
const AFTER = 'if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner();';
// acme-orders: status loses PENDING (its guide published), customerId becomes required (its guide not published), and a
// compatible new operation.
const ordersComparison = (stale: string | null = null) => ({
  ...comparison,
  key: 'acme/orders-contracts 7',
  operations: [
    { key: 'GET /orders/{id}', operation: 'getOrder', path: 'GET /orders/{id}', direction: null, consumers: 'aucun consommateur vu dans le trafic', seen: false, samples: null, impact: 'pas encore rejoué', rows: [
      { key: '0', text: 'PENDING retirée de l\'énumération status de la réponse', verdict: 'breaking', label: 'cassant', unpublished: null, guide: {
        title: 'Guide de migration : status sans PENDING',
        before: { title: 'Avant (v2.4.1)', code: BEFORE },
        after: { title: 'Après (v3.0.0)', code: AFTER },
        removed: null,
        example: 'tiré de l\'exemple vérifié « commande en attente »',
        reviewed: stale ? 'relu par orders-team le 2026-10-01' : 'relu par orders-team le 2026-12-08',
        stale } }] },
    { key: 'POST /orders', operation: 'createOrder', path: 'POST /orders', direction: null, consumers: 'aucun consommateur vu dans le trafic', seen: false, samples: null, impact: 'pas encore rejoué', rows: [
      { key: '0', text: 'body.customerId devient requis', verdict: 'breaking', label: 'cassant', guide: null, unpublished: 'guide de migration non publié' }] },
    { key: 'GET /orders/{id}/tracking', operation: 'getOrderTracking', path: 'GET /orders/{id}/tracking', direction: null, consumers: 'aucun consommateur vu dans le trafic', seen: false, samples: null, impact: 'pas encore rejoué', rows: [
      { key: '0', text: 'opération ajoutée', verdict: 'compatible', label: 'compatible', guide: null, unpublished: null }] }
  ]
});

// The cell of a change, found by its text in the table.
const changeCell = (text: string) => screen.getAllByRole('cell').find(cell => cell.textContent?.startsWith(text)) as HTMLElement;

afterEach(cleanup);

describe('ApiChangesView', () => {
  it('puts the migration panel of each comparison that breaks something, and copies its own command (FR-505)', () => {
    const migration = { command: 'foundry migrate acme-payments --to 3.0.0', does: '', apply: { command: 'foundry migrate acme-payments --to 3.0.0 --apply', does: '' }, result: '', client: { text: '', command: '', lock: 'sans verrou' }, tools: '' };
    const older = { ...comparison, key: 'other', versions: 'v2.4.0 → v2.4.1' };
    const vm = viewModel({ comparisons: [{ ...comparison, migration }, { ...older, migration }, { ...older, key: 'none' }], copied: { key: 'other', which: 'list' } });
    render(<ApiChangesView viewModel={vm} />);
    const panels = screen.getAllByRole('region', { name: /^\[ui\.changes\.migration\.title\]/ });
    expect(panels.map(panel => within(panel).getAllByRole('status').map(status => status.textContent))).toEqual([['', ''], ['[ui.changes.migration.copied]', '']]);
    const second = screen.getByRole('region', { name: '[ui.changes.migration.title] v2.4.0 → v2.4.1' });
    fireEvent.click(within(second).getByRole('button', { name: '[ui.changes.migration.copy]' }));
    expect(vm.copy).toHaveBeenCalledWith(vm.comparisons![1], 'list');
    fireEvent.click(within(second).getByRole('button', { name: '[ui.changes.migration.apply.copy]' }));
    expect(vm.copy).toHaveBeenLastCalledWith(vm.comparisons![1], 'apply');
  });

  it('writes the versions, the pull request, the date and each change under its operation with its verdict as rendered', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel()} />);
    expect(container.querySelector('section#changes h2#changes-title')?.textContent).toBe('acme-payments');
    const article = container.querySelector('article.comparison');
    expect(article?.querySelector('h3')?.textContent).toBe('v2.4.1 → v3.0.0');
    expect(article?.querySelector('.state a')?.getAttribute('href')).toBe('https://github.com/acme/payments-contracts/pull/42');
    expect(article?.querySelector('.compared')?.textContent).toBe('comparée le 2026-12-09 à 09:50');
    expect([...container.querySelectorAll('tbody')].map(group => [...group.querySelectorAll('tr')].map(row => [...row.children].map(cell => cell.textContent))))
      .toEqual([
        [['refunds.createPOST /refunds5 échantillons de trafic · 1 240 appels représentés · le 2026-12-09', 'champ reason retiré de la réponse', 'cassant', 'billing-service, checkout-service',
          '17 exemples sur 61 échouent · 2026-12-11 10:42'],
          ['champ facultatif metadata ajouté à la requête', 'compatible']],
        [['refunds.getGET /refunds/{id}pas de trafic observé', 'PARTIALLY_REFUNDED ajoutée à l\'énumération status de la réponse', 'risqué pour les clients',
          'aucun consommateur vu dans le trafic', 'compatible · 2026-12-11 10:42']]]);
    expect(container.querySelector('tbody th')?.getAttribute('rowspan')).toBe('2');
    expect([...container.querySelectorAll('thead th')].map(header => header.textContent))
      .toEqual(['[ui.changes.operation]', '[ui.changes.change]', '[ui.changes.verdict]', '[ui.changes.consumers.column]', '[ui.changes.impact.column]']);
    expect([...container.querySelectorAll('td.consumers')].map(cell => [cell.getAttribute('rowspan'), cell.className]))
      .toEqual([['2', 'consumers'], ['1', 'consumers none']]);
    expect([...container.querySelectorAll('.verdict')].map(verdict => verdict.className)).toEqual(['verdict breaking', 'verdict compatible', 'verdict risky']);
    expect(container.querySelector('.empty, .note')).toBeNull();
  });

  // EP-003-S07 (FR-303): the subscription of the caller's team, each one withdrawn by its button, and « Déclarer un
  // abonnement » to the subject chosen.
  it('lists the subscriptions of the team, withdraws one and declares the subject chosen', () => {
    const withdraw = vi.fn();
    const declare = vi.fn();
    const choose = vi.fn();
    render(<ApiChangesView viewModel={viewModel({ subscription, withdraw, declare, choose, chosen: 'refunds.get', label: key => ({
      'ui.changes.subscription': 'Abonnement de votre équipe', 'ui.changes.subscription.subject': 'Abonnement à',
      'ui.changes.subscription.declare': 'Déclarer un abonnement', 'ui.changes.subscription.withdraw': 'Retirer l\'abonnement'
    } as Record<string, string>)[key] ?? key })} />);
    const zone = screen.getByRole('region', { name: 'Abonnement de votre équipe' });

    expect(within(zone).getByText('refunds.create · déclaré le 2026-12-10')).toBeTruthy();
    fireEvent.click(within(zone).getByRole('button', { name: 'Retirer l\'abonnement — refunds.create · déclaré le 2026-12-10' }));
    expect(withdraw).toHaveBeenCalledWith('refunds.create');
    const subject = within(zone).getByLabelText('Abonnement à') as HTMLSelectElement;
    expect([...subject.options].map(option => option.text)).toEqual(['toute l\'API', 'refunds.get']);
    expect(subject.value).toBe('refunds.get');
    fireEvent.change(subject, { target: { value: '' } });
    expect(choose).toHaveBeenCalledWith('');
    fireEvent.click(within(zone).getByRole('button', { name: 'Déclarer un abonnement' }));
    expect(declare).toHaveBeenCalled();
  });

  it('shows no subscription zone until the subscriptions are read, and disables its buttons while a change is under way', () => {
    render(<ApiChangesView viewModel={viewModel()} />);
    expect(screen.queryByRole('button', { name: '[ui.changes.subscription.declare]' })).toBeNull();
    cleanup();
    render(<ApiChangesView viewModel={viewModel({ subscription: { mine: subscription.mine, choices: [] }, busy: true })} />);
    expect((screen.getByRole('button', { name: subscription.mine[0]!.withdraw }) as HTMLButtonElement).disabled).toBe(true);
    expect(screen.queryByRole('button', { name: '[ui.changes.subscription.declare]' })).toBeNull();
    expect(screen.queryByRole('combobox', { name: '[ui.changes.subscription.subject]' })).toBeNull();
  });

  it('marks a merged comparison', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel({ comparisons: [{ ...comparison, merged: true, stateText: 'fusionnée le 2026-12-10 à 14:05' }] })} />);
    expect(container.querySelector('.state.merged')?.textContent).toBe('fusionnée le 2026-12-10 à 14:05');
  });

  it('says why a comparison lists no change, without a table', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel({ comparisons: [{ ...comparison, note: 'non classée', operations: [] }] })} />);
    expect(container.querySelector('.note')?.textContent).toBe('non classée');
    expect(container.querySelector('table')).toBeNull();
  });

  it('says « première version, rien à comparer » without a comparison, and only its header until the page is read', () => {
    const first = render(<ApiChangesView viewModel={viewModel({ comparisons: [], empty: 'première version, rien à comparer · importée le 2026-12-01 à 08:00' })} />);
    expect(first.container.querySelector('.empty')?.textContent).toBe('première version, rien à comparer · importée le 2026-12-01 à 08:00');
    expect(first.container.querySelector('article')).toBeNull();
    cleanup();
    const reading = render(<ApiChangesView viewModel={viewModel({ comparisons: null })} />);
    expect(reading.container.querySelector('h2')).not.toBeNull();
    expect(reading.container.querySelector('article, .empty')).toBeNull();
  });

  it('shows the replay pull request of the version, its link and its examples, and those of removed operations apart', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel({ comparisons: [{ ...comparison, replay }] })} />);
    expect(container.querySelector('.replay a')?.getAttribute('href')).toBe('https://github.com/acme/payments-contracts/pull/101');
    expect(container.querySelector('.replay')?.textContent).toBe('PR de rejeu ouverte le 2026-12-10 · 61 exemples, pas encore importés');
    cleanup();
    const imported = { ...replay, examples: '61 exemples disponibles sur le mock de la v3.0.0 depuis le 2026-12-10 à 11:20', imported: true, withdrawn: '3 exemples d\'opérations retirées, non rejoués' };
    const later = render(<ApiChangesView viewModel={viewModel({ comparisons: [{ ...comparison, replay: imported }] })} />);
    expect(later.container.querySelector('.replay .imported')?.textContent).toBe('61 exemples disponibles sur le mock de la v3.0.0 depuis le 2026-12-10 à 11:20');
    expect(later.container.querySelector('.replay .withdrawn')?.textContent).toBe('3 exemples d\'opérations retirées, non rejoués');
  });

  it('shows under each operation the traffic samples its replay writes, counts only, or « pas de trafic observé »', () => {
    render(<ApiChangesView viewModel={viewModel({ comparisons: [{ ...comparison, replay }] })} />);
    const refunds = screen.getByRole('rowheader', { name: /refunds\.create/ });
    expect(within(refunds).getByText('5 échantillons de trafic · 1 240 appels représentés · le 2026-12-09')).toBeTruthy();
    expect(within(screen.getByRole('rowheader', { name: /refunds\.get/ })).getByText('pas de trafic observé')).toBeTruthy();
  });

  it('shows beside each operation, in the column « Impact rejoué », what the replay test found, dated (AC-01, AC-03)', () => {
    render(<ApiChangesView viewModel={viewModel({ impactHead: 'Impact rejoué' })} />);
    expect(screen.getByRole('columnheader', { name: 'Impact rejoué' })).toBeTruthy();
    expect(screen.getByRole('cell', { name: '17 exemples sur 61 échouent · 2026-12-11 10:42' })).toBeTruthy();
    expect(screen.getByRole('cell', { name: 'compatible · 2026-12-11 10:42' })).toBeTruthy();
  });

  it('keeps the result and the date of a replay test older than the threshold, the page marked « ancienne » (AC-05)', () => {
    render(<ApiChangesView viewModel={viewModel({ verification: { text: 'vérifiée le 2026-12-20 à 06:00', stale: 'ancienne' } })} />);
    expect(screen.getByRole('cell', { name: '17 exemples sur 61 échouent · 2026-12-11 10:42' })).toBeTruthy();
    expect(screen.getByText('ancienne')).toBeTruthy();
  });

  it('dates the last verification of the page and marks it « ancienne »', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel({ verification: { text: 'vérifiée le 2026-12-20 à 06:00', stale: 'ancienne' } })} />);
    expect(container.querySelector('.verified')?.textContent).toBe('vérifiée le 2026-12-20 à 06:00 · ancienne');
    expect(container.querySelector('.verified .stale')?.textContent).toBe('ancienne');
  });

  it('goes back to the catalogue from its crumbs', () => {
    const back = vi.fn();
    const { container } = render(<ApiChangesView viewModel={viewModel({ back })} />);
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.changes.catalogue] › [ui.changes.title] › acme-payments');
    fireEvent.click(container.querySelector('nav.crumbs button')!);
    expect(back).toHaveBeenCalled();
  });

  // EP-003-S09 AC-01: under the breaking change, the guide published, its calls before and after and its dated review.
  it('shows under a breaking change its guide published: the call before and after and « relu par … le … »', () => {
    render(<ApiChangesView viewModel={viewModel({ name: 'acme-orders', comparisons: [ordersComparison()] })} />);
    const guide = within(changeCell('PENDING retirée')).getByRole('region', { name: 'Guide de migration : status sans PENDING' });
    expect(within(guide).getByRole('figure', { name: 'Avant (v2.4.1)' }).textContent).toContain(BEFORE);
    expect(within(guide).getByRole('figure', { name: 'Après (v3.0.0)' }).textContent).toContain(AFTER);
    expect(within(guide).getByText('tiré de l\'exemple vérifié « commande en attente »')).toBeTruthy();
    expect(within(guide).getByText('relu par orders-team le 2026-12-08')).toBeTruthy();
    expect(within(guide).queryByText('ancien')).toBeNull();
  });

  // AC-02, AC-03: « guide de migration non publié » and nothing else under the first; nothing under a compatible change.
  it('says « guide de migration non publié » under a breaking change without guide published, and nothing under a compatible one', () => {
    render(<ApiChangesView viewModel={viewModel({ name: 'acme-orders', comparisons: [ordersComparison()] })} />);
    const customerId = changeCell('body.customerId devient requis');
    expect(within(customerId).getByText('guide de migration non publié')).toBeTruthy();
    expect(within(customerId).queryByRole('region')).toBeNull();
    expect(within(customerId).queryByText(/relu/)).toBeNull();
    const tracking = changeCell('opération ajoutée');
    expect(tracking.textContent).toBe('opération ajoutée');
    expect(screen.getAllByText('guide de migration non publié')).toHaveLength(1);
  });

  // AC-04: the date of the review shown, and « ancien ».
  it('marks « ancien » a guide reviewed beyond the threshold, its date shown', () => {
    render(<ApiChangesView viewModel={viewModel({ name: 'acme-orders', comparisons: [ordersComparison('ancien')] })} />);
    const guide = screen.getByRole('region', { name: 'Guide de migration : status sans PENDING' });
    expect(within(guide).getByText(/relu par orders-team le 2026-10-01/).textContent).toBe('relu par orders-team le 2026-10-01 · ancien');
  });

  it('links the page in Markdown for an agent', () => {
    render(<ApiChangesView viewModel={viewModel()} />);
    expect(screen.getByRole('link', { name: '[ui.changes.context]' }).getAttribute('href')).toBe('http://foundry/api/portal/apis/acme-payments/changes.md');
  });

  it('shows, of an Events API, what Foundry compares, each channel with its direction, what was not compared, and no replayed impact', () => {
    const events = {
      ...comparison,
      notCompared: ['orders/created (l\'API envoie) · OrderCreated · contenu : écrit en Avro'],
      operations: [{ key: 'SEND orders/legacy', operation: 'orders/legacy', path: null, direction: 'l\'API envoie', consumers: 'aucune équipe abonnée', seen: false, samples: null, impact: '',
        rows: [{ key: '0', text: 'canal retiré', verdict: 'breaking', label: 'cassant', guide: null, unpublished: null }] }]
    };
    render(<ApiChangesView viewModel={viewModel({ comparisons: [events], scope: 'Foundry compare les canaux.', operationHead: 'Canal', impactHead: null })} />);
    expect(screen.getByText('Foundry compare les canaux.')).toBeDefined();
    expect(within(screen.getByRole('region', { name: '[ui.changes.event.notCompared]' })).getByRole('listitem').textContent).toContain('écrit en Avro');
    expect(screen.getAllByRole('columnheader').map(head => head.textContent)).toEqual(['Canal', '[ui.changes.change]', '[ui.changes.verdict]', '[ui.changes.consumers.column]']);
    expect(screen.getByRole('rowheader').textContent).toBe('orders/legacyl\'API envoie');
    expect(screen.getAllByRole('cell').map(cell => cell.textContent)).toEqual(['canal retiré', 'cassant', 'aucune équipe abonnée']);
  });

  it('shows, of a gRPC service, what a change does to the exchanges and to the code under its words, and the service its next version is', () => {
    const service = {
      ...comparison,
      proposedApi: 'La v2 est un autre service, acme.payments.v2.RefundService.',
      leftAside: 'La même pull request touche aussi acme.payments.v1.RefundService.',
      operations: [{ key: 'MESSAGE RefundRequest', operation: 'RefundRequest', path: null, direction: 'message · utilisé par CreateRefund', consumers: 'aucune équipe abonnée', seen: false, samples: null, impact: '',
        rows: [{ key: '0', text: 'champ amount : le numéro change (2 → 5)', effects: 'les échanges cassent · le code du client ne change pas', verdict: 'breaking', label: 'cassant', guide: null, unpublished: null }] }]
    };
    render(<ApiChangesView viewModel={viewModel({ comparisons: [service], scope: 'Foundry compare les méthodes.', operationHead: 'Méthode ou message', impactHead: null })} />);
    expect(screen.getByText('La v2 est un autre service, acme.payments.v2.RefundService.')).toBeDefined();
    expect(screen.getByText('La même pull request touche aussi acme.payments.v1.RefundService.')).toBeDefined();
    expect(within(screen.getByRole('cell', { name: /champ amount/ })).getByText('les échanges cassent · le code du client ne change pas')).toBeDefined();
  });
});
