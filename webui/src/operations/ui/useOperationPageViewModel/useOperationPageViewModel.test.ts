import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiPage, type OperationField } from '../../../shared/kernel/foundry';
import { anApiPage, anOperationTrial, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useOperationPageViewModel, type OperationPageViewModelInput } from './useOperationPageViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.operations.card.line': '{0} · version {1}',
  'ui.operations.verified': 'vérifié le {0}',
  'ui.operations.stale': '{0} · ancienne',
  'ui.operations.noGroup': 'Sans groupe',
  'ui.operations.type.integer': 'entier',
  'ui.operations.type.unit': '{0} en {1}',
  'ui.operations.required': 'requis',
  'ui.operations.separator': ' · ',
  'ui.operations.rule.between': 'de {0} à {1}',
  'ui.operations.number.group': ' ',
  'ui.refusal.OperationNotFound': 'Opération introuvable dans la version en vigueur',
  'ui.operations.examples': 'Exemples relus et livrés',
  'ui.operations.examples.nominal': 'nominal',
  'ui.operations.examples.technique': 'technique : {0}',
  'ui.operations.examples.provenance': 'provenance : {0}',
  'ui.operations.examples.reviewed': 'relu et livré',
  'ui.operations.examples.reviewedByUndated': 'relu par {0}',
  'ui.operations.examples.automatic': 'accepté par la règle automatique, non relu',
  'ui.operations.examples.delivered': 'livré le {0}',
  'ui.origin.kind.dictionary': 'dictionnaire',
  'ui.technique.nominal': 'Nominal',
  'ui.operations.traffic.calls.many': '{0} sur {1} appels',
  'ui.operations.traffic.observed.many': '{0} appels observés',
  'ui.operations.traffic.card.many': '{0} opérations observées sur {1}',
  'ui.operations.consumers.calls.many': '{0} · {1} appels',
  'ui.operations.consumers.unidentified': 'appelant non identifié',
  'ui.operations.consumers.seen': 'vu le {0} à {1}',
  'ui.operations.traffic.dated': '{0} · comptes du {1} · vu il y a {2}',
  'ui.catalogue.age.hours': '{0} h',
  'ui.catalogue.protocol.REST': 'REST',
  'ui.api.tab.operations': 'Opérations',
  'ui.api.tab.examples': 'Exemples',
  'ui.api.tab.changes': 'Changements',
  'ui.api.tab.quality': 'Qualité',
  'ui.catalogue.audit.notYet': 'pas encore audité',
  'ui.catalogue.divergences.notObserved': 'pas de trafic observé',
  'ui.catalogue.divergences.none': '0 écart contrat / trafic',
  'ui.catalogue.divergences.checked': '{0} · {1}',
  'ui.catalogue.verified': 'vérifié il y a {0}'
};

const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

const amount: OperationField = {
  name: 'amount', place: 'body', type: { kind: 'integer', items: null, format: null, unit: 'centimes' }, required: true,
  rules: { values: [], minimum: { value: '1', exclusive: false }, maximum: { value: '99999999', exclusive: false }, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null }
};

const operations = [
  { operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements' },
  { operation: 'GET /health', key: 'GET /health', group: null }
];

const apiPage = anApiPage({ verifiedAt: local(2026, 12, 9, 10, 40), operations });
// EP-001-S07: an example a person reviewed, whose review is not dated (an older line of the journal), and one of the team's rule.
const delivered = { kind: 'nominal' as const, status: '201', technique: 'nominal', origins: ['dictionary'], reviewedAt: null, deliveredAt: 'not a date', verified: false, lastTest: null };
const refundsPage: ApiPage = { ...apiPage, operation: { operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', fields: [amount],
  examples: { reviewed: [{ ...delivered, example: 'remboursement-total', reviewedBy: 'Inès Garnier' }],
    automatic: [{ ...delivered, example: 'remboursement-partiel', reviewedBy: null }], allVerified: false } } };

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<OperationPageViewModelInput> = {}) {
  const onRefusal = vi.fn();
  const onBack = vi.fn();
  const copyText = vi.fn(async () => {});
  const api = fakeFoundryApi({ apiPage: async () => apiPage, operationPage: async () => refundsPage, ...overrides });
  const hook = renderHook((props: Partial<OperationPageViewModelInput>) =>
    useOperationPageViewModel({ api, name: 'acme-payments', labels, onRefusal, onBack, copyText, ...input, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal, onBack, copyText };
}

// The fact of the card of the API of that key (EP-001-S23): its detail and whether it is stale.
const fact = (vm: { cardFacts: { key: string; detail: string | null; stale: boolean }[] }, key: string) =>
  vm.cardFacts.filter(one => one.key === key).map(one => [one.detail, one.stale])[0];

describe('useOperationPageViewModel', () => {
  it('shows nothing of the API until Foundry answers', () => {
    const hook = setup({ apiPage: () => new Promise(() => {}) });
    expect([hook.result.current.card, hook.result.current.cardFacts, hook.result.current.mockUrl, hook.result.current.operation]).toEqual([null, [], null, null]);
    expect([hook.result.current.name, hook.result.current.groups, hook.result.current.chosen]).toEqual(['acme-payments', [], null]);
    hook.unmount();
  });

  it('reads the page of the API: its card, the date of the last pass, the address of its mock and its operations by group', async () => {
    const read = vi.fn(async () => apiPage);
    const hook = setup({ apiPage: read });
    await waitFor(() => expect(hook.result.current.card).not.toBeNull());
    expect(read).toHaveBeenCalledWith('acme-payments');
    expect([hook.result.current.card, fact(hook.result.current, 'updated'), hook.result.current.mockUrl])
      .toEqual(['payments-team · version 2.3.0', ['vérifié le 2026-12-09 10:40', false], 'https://microcks.acme.internal/rest/acme-payments/2.3.0']);
    expect(hook.result.current.groups.map(group => `${group.name}: ${group.operations.map(operation => operation.operation).join(', ')}`))
      .toEqual(['remboursements: refunds.create', 'Sans groupe: GET /health']);
    hook.unmount();
  });

  it('leads to the contract in force of an API that has one, and nowhere for a contract only proposed', async () => {
    const opened = async (downloadable: boolean) => {
      const hook = setup({ apiPage: async () => ({ ...apiPage, downloadable }) });
      await waitFor(() => expect(hook.result.current.card).not.toBeNull());
      return hook.result.current.contract;
    };
    expect(await opened(true)).toBe('http://foundry/api/portal/apis/acme-payments/contract');
    expect(await opened(false)).toBeNull();
  });

  it('leads to the example shown in Microcks, else to the operation, and nowhere without Microcks', async () => {
    const reviewed = ['imported', 'delivered'].map(example => ({ ...delivered, example, reviewedBy: 'Inès Garnier' }));
    const opened = async (more: object, examples: typeof reviewed) => {
      const page: ApiPage = { ...apiPage, operation: { operation: 'refunds.create', key: 'POST /refunds', group: null, fields: [], examples: { reviewed: examples, automatic: [], allVerified: false }, ...more } };
      const hook = setup({ operationPage: vi.fn(async () => page) }, { operation: 'refunds.create' });
      await waitFor(() => expect(hook.result.current.operation).not.toBeNull());
      return hook;
    };
    const hook = await opened({ microcksUrl: 'operation' }, reviewed.map((example, index) => index === 0 ? { ...example, microcksUrl: 'example' } : example));
    expect(hook.result.current.microcksUrl).toBe('example');
    act(() => hook.result.current.showExample('delivered'));
    expect(hook.result.current.microcksUrl).toBe('operation');
    expect((await opened({ microcksUrl: 'operation' }, [])).result.current.microcksUrl).toBe('operation');
    expect((await opened({}, reviewed)).result.current.microcksUrl).toBeNull();
  });

  // EP-001-S22 (AC-01): the reviewed examples by tabs, the first four then « +2 », the first shown until another is chosen;
  // another operation starts again from its first example.
  it('shows the reviewed examples by tabs, four then the others on demand, the first until another is chosen', async () => {
    const six = ['a', 'b', 'c', 'd', 'e', 'f'].map(example => ({ ...delivered, example, reviewedBy: 'Inès Garnier' }));
    const page: ApiPage = { ...apiPage, operation: { operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', fields: [amount],
      examples: { reviewed: six, automatic: [], allVerified: false } } };
    const hook = setup({ operationPage: vi.fn(async () => page) });
    await waitFor(() => expect(hook.result.current.card).not.toBeNull());
    act(() => hook.result.current.choose('refunds.create'));
    await waitFor(() => expect(hook.result.current.exampleTabs).not.toBeNull());
    expect([hook.result.current.exampleTabs?.tabs.map(line => line.key), hook.result.current.exampleTabs?.more, hook.result.current.exampleTabs?.shown?.key])
      .toEqual([['a', 'b', 'c', 'd'], 2, 'a']);
    act(() => hook.result.current.showExample('c'));
    expect(hook.result.current.exampleTabs?.shown?.key).toBe('c');
    act(() => hook.result.current.showAllExamples());
    expect([hook.result.current.exampleTabs?.tabs.length, hook.result.current.exampleTabs?.more, hook.result.current.exampleTabs?.shown?.key]).toEqual([6, 0, 'c']);
    act(() => hook.result.current.backToApi());
    await waitFor(() => expect(hook.result.current.exampleTabs).toBeNull());
    hook.unmount();
  });

  it('dates a stale page « ancienne »', async () => {
    const hook = setup({ apiPage: async () => ({ ...apiPage, stale: true }) });
    await waitFor(() => expect(fact(hook.result.current, 'updated')).toEqual(['vérifié le 2026-12-09 10:40 · ancienne', true]));
    hook.unmount();
  });

  it('reads the operation chosen and writes each field of its request with its type and its rules', async () => {
    const operationPage = vi.fn(async () => refundsPage);
    const hook = setup({ operationPage });
    await waitFor(() => expect(hook.result.current.card).not.toBeNull());
    act(() => hook.result.current.choose('refunds.create'));
    await waitFor(() => expect(hook.result.current.operation).not.toBeNull());
    expect(operationPage).toHaveBeenCalledWith('acme-payments', 'refunds.create');
    expect(hook.result.current.chosen).toBe('refunds.create');
    expect(hook.result.current.operation).toEqual({ name: 'refunds.create', key: 'POST /refunds', verb: 'POST', path: '/refunds', group: 'remboursements', description: null, rows: [
      { key: 'body amount', name: 'amount', place: null, type: 'entier en centimes', rule: 'requis · de 1 à 99 999 999', seen: null, added: null, meaning: { deprecated: null, description: null, values: [] } }],
      answers: null, access: null, mockSkipsAccess: false, awaitsMeanings: false, divergences: 'pas de trafic observé',
      examples: {
        title: 'Exemples relus et livrés',
        subtitle: null,
        reviewed: [{ key: 'remboursement-total', name: 'remboursement-total', kind: 'nominal', technique: 'technique : Nominal',
          provenance: 'provenance : dictionnaire', standing: 'relu et livré', by: 'relu par Inès Garnier', verified: false, badge: null, replayed: null,
          tab: 'remboursement-total', exchange: null }],
        automatic: [{ key: 'remboursement-partiel', name: 'remboursement-partiel', kind: 'nominal', technique: 'technique : Nominal',
          provenance: 'provenance : dictionnaire', standing: 'accepté par la règle automatique, non relu', by: 'livré le ', verified: false, badge: null, replayed: null,
          tab: 'remboursement-partiel', exchange: null }] },
      traffic: null, trafficStale: false, seenColumn: false, consumers: null });
    act(() => hook.result.current.backToApi());
    await waitFor(() => expect(hook.result.current.chosen).toBeNull());
    expect(hook.result.current.operation).toBeNull();
    hook.unmount();
  });

  // EP-001-S18 (FR-103): the description the contract writes of the operation, as written; none when it writes none.
  it('shows the description of the operation chosen as the contract writes it, and none when it writes none', async () => {
    const described = vi.fn(async () => ({ ...refundsPage, operation: { ...refundsPage.operation!, description: 'Rembourse tout ou partie d\'un paiement capturé.' } }));
    const hook = setup({ operationPage: described });
    await waitFor(() => expect(hook.result.current.card).not.toBeNull());
    act(() => hook.result.current.choose('refunds.create'));
    await waitFor(() => expect(hook.result.current.operation?.description).toBe('Rembourse tout ou partie d\'un paiement capturé.'));
    hook.unmount();
    const silent = setup({ operationPage: vi.fn(async () => refundsPage) });
    await waitFor(() => expect(silent.result.current.card).not.toBeNull());
    act(() => silent.result.current.choose('refunds.create'));
    await waitFor(() => expect(silent.result.current.operation).not.toBeNull());
    expect(silent.result.current.operation?.description).toBeNull();
    silent.unmount();
  });

  // EP-001-S08: the trial of the operation chosen on its mock, its panel opened by « Essayer », closed with another operation.
  it('reads the trial of the operation chosen, opens and closes its panel, and closes it when another operation is chosen', async () => {
    const trial = anOperationTrial();
    const hook = setup({ operationPage: async (_name, operation) => operation === 'refunds.create'
      ? { ...refundsPage, operation: { ...refundsPage.operation!, trial } }
      : { ...refundsPage, operation: { ...refundsPage.operation!, operation, trial } } }, { operation: 'refunds.create' });
    await waitFor(() => expect(hook.result.current.trial).toEqual(trial));
    expect(hook.result.current.trialOpen).toBe(false);
    act(() => hook.result.current.openTrial());
    expect(hook.result.current.trialOpen).toBe(true);
    act(() => hook.result.current.closeTrial());
    expect(hook.result.current.trialOpen).toBe(false);
    act(() => hook.result.current.openTrial());
    act(() => hook.result.current.choose('GET /health'));
    await waitFor(() => expect(hook.result.current.operation?.name).toBe('GET /health'));
    expect(hook.result.current.trialOpen).toBe(false);
    hook.unmount();
  });

  it('offers no trial when Foundry knows no Microcks, even asked to open it', async () => {
    const hook = setup({}, { operation: 'refunds.create' });
    await waitFor(() => expect(hook.result.current.operation).not.toBeNull());
    act(() => hook.result.current.openTrial());
    expect([hook.result.current.trial, hook.result.current.trialOpen]).toEqual([null, false]);
    hook.unmount();
  });

  // EP-001-S11: the operations observed on the card, and each field of the operation in how many calls it appears.
  it('reads the traffic counted of the API and of the operation chosen, each field in how many calls of recette it appears', async () => {
    const countedAt = local(2026, 12, 9, 8, 30);
    const counted: ApiPage = {
      ...refundsPage,
      traffic: { observed: 12, operations: 14, countedAt, ageMinutes: 120, stale: false },
      operation: { ...refundsPage.operation!, traffic: { observed: true, calls: 1284, countedAt, ageMinutes: 120, stale: true, fields: [{ name: 'amount', calls: 1102 }],
        consumers: [{ service: 'checkout-service', calls: 1244 }], unidentified: 40 } }
    };
    const hook = setup({ operationPage: async () => counted }, { operation: 'refunds.create' });
    await waitFor(() => expect(hook.result.current.operation).not.toBeNull());
    expect(fact(hook.result.current, 'traffic')).toEqual(['12 opérations observées sur 14 · comptes du 2026-12-09 08:30 · vu il y a 2 h', false]);
    const operation = hook.result.current.operation!;
    expect([operation.traffic, operation.trafficStale, operation.seenColumn, operation.rows.map(row => row.seen)])
      .toEqual(['1 284 appels observés · comptes du 2026-12-09 08:30 · vu il y a 2 h · ancienne', true, true, ['1 102 sur 1 284 appels']]);
    // EP-003-S01: the services seen calling it, then the calls of no named caller, dated.
    expect(operation.consumers).toEqual({
      lines: ['checkout-service · 1 244 appels', 'appelant non identifié · 40 appels'], seen: 'vu le 2026-12-09 à 08:30 · ancienne', stale: true });
    hook.unmount();
  });

  // EP-001-S23 (AC-02, AC-03): the divergences of the operation chosen, dated as those of its API, and the version on the
  // fields the version in force added.
  it('writes the divergences of the operation chosen and marks the fields the version in force added', async () => {
    const page: ApiPage = {
      ...refundsPage,
      divergences: { api: { breaking: 0, nonBreaking: 0, accepted: 0, checkedAt: '2026-12-09T08:30:00Z', ageMinutes: 120 }, operations: [] },
      operation: { ...refundsPage.operation!, added: { version: '3.0.0', fields: [{ place: 'body', name: 'amount' }] } }
    };
    const hook = setup({ operationPage: async () => page }, { operation: 'refunds.create' });
    await waitFor(() => expect(hook.result.current.operation).not.toBeNull());
    const operation = hook.result.current.operation!;
    expect([operation.rows.map(row => row.added), operation.divergences]).toEqual([['v3.0.0'], '0 écart contrat / trafic · vérifié il y a 2 h']);
    hook.unmount();
  });

  it('opens on the operation the search found, read at once', async () => {
    const read = vi.fn(async () => apiPage);
    const operationPage = vi.fn(async () => refundsPage);
    const hook = setup({ apiPage: read, operationPage }, { operation: 'refunds.create' });
    await waitFor(() => expect(hook.result.current.operation?.name).toBe('refunds.create'));
    expect(hook.result.current.chosen).toBe('refunds.create');
    expect(operationPage).toHaveBeenCalledWith('acme-payments', 'refunds.create');
    expect(read).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('says on the page that the version in force no longer holds the operation chosen, never to the shell', async () => {
    const hook = setup({ operationPage: async () => { throw new FoundryRefusal('Opération introuvable dans la version en vigueur', 'OperationNotFound', ['acme-payments', 'refunds.cancel']); } });
    await waitFor(() => expect(hook.result.current.card).not.toBeNull());
    act(() => hook.result.current.choose('refunds.cancel'));
    await waitFor(() => expect(hook.result.current.notFound).toBe('Opération introuvable dans la version en vigueur'));
    expect([hook.result.current.operation, hook.onRefusal.mock.calls.length]).toEqual([null, 0]);
    act(() => hook.result.current.backToApi());
    await waitFor(() => expect(hook.result.current.notFound).toBeNull());
    hook.unmount();
  });

  // An API only proposed has a page and no operation in force yet: its page stays one click away.
  it('says on the page of an API only proposed that the operation is not in force, with the way back to the API', async () => {
    const proposed: ApiPage = { ...apiPage, operations: [] };
    const hook = setup({ apiPage: async () => proposed, operationPage: async () => { throw new FoundryRefusal('aucune API de ce nom', 'ApiNotInCatalogue', ['acme-payments']); } }, { operation: 'refunds.create' });
    await waitFor(() => expect(hook.result.current.notFound).toBe('Opération introuvable dans la version en vigueur'));
    expect([hook.result.current.card, hook.result.current.operation, hook.onRefusal.mock.calls.length]).toEqual(['payments-team · version 2.3.0', null, 0]);
    act(() => hook.result.current.backToApi());
    await waitFor(() => expect(hook.result.current.notFound).toBeNull());
    expect(hook.result.current.header).not.toBeNull();
    hook.unmount();
  });

  it('hands the refusal of an API the catalogue does not hold to the shell, an operation chosen or not', async () => {
    const unknown = async () => { throw new FoundryRefusal('aucune API legacy dans le catalogue', 'ApiNotInCatalogue', ['legacy']); };
    const hook = setup({ apiPage: unknown, operationPage: unknown }, { operation: 'refunds.create' });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'aucune API legacy dans le catalogue', reason: 'ApiNotInCatalogue', parameters: ['legacy'] }));
    expect(hook.result.current.notFound).toBeNull();
    hook.unmount();
  });

  it('hands any other refusal to the shell', async () => {
    const hook = setup({ apiPage: async () => { throw new FoundryRefusal('aucune API legacy dans le catalogue', 'ApiNotInCatalogue', ['legacy']); } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'aucune API legacy dans le catalogue', reason: 'ApiNotInCatalogue', parameters: ['legacy'] }));
    expect(hook.result.current.notFound).toBeNull();
    hook.unmount();
  });

  it('copies the address of the mock and says so; nothing to copy without one', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.card).not.toBeNull());
    act(() => hook.result.current.copy());
    await waitFor(() => expect(hook.result.current.copied).toBe(true));
    expect(hook.copyText).toHaveBeenCalledWith('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    hook.unmount();

    const none = setup({ apiPage: async () => ({ ...apiPage, mockUrl: null }) });
    await waitFor(() => expect(none.result.current.card).not.toBeNull());
    act(() => none.result.current.copy());
    expect([none.result.current.mockUrl, none.copyText.mock.calls.length]).toEqual([null, 0]);
    none.unmount();
  });

  // EP-002-S01 (FR-206, AC-01): the button copies the Markdown Foundry writes for the operation chosen, at its address.
  it('copies the context of the operation chosen for an agent, as Foundry writes it, and says so', async () => {
    const operationContext = vi.fn(async () => '# Contexte d\'une opération pour un agent\n');
    const hook = setup({ operationContext }, { operation: 'refunds.create' });
    await waitFor(() => expect(hook.result.current.operation).not.toBeNull());
    expect(hook.result.current.contextCopied).toBe(false);
    act(() => hook.result.current.copyContext());
    await waitFor(() => expect(hook.result.current.contextCopied).toBe(true));
    expect(operationContext).toHaveBeenCalledWith('acme-payments', 'refunds.create');
    expect(hook.copyText).toHaveBeenCalledWith('# Contexte d\'une opération pour un agent\n');
    act(() => hook.result.current.choose('GET /health'));
    expect(hook.result.current.contextCopied).toBe(false);
    hook.unmount();
  });

  it('copies no context before an operation is chosen, and hands a refusal of Foundry or of the browser to the shell', async () => {
    const operationContext = vi.fn(async () => 'context');
    const none = setup({ operationContext });
    await waitFor(() => expect(none.result.current.card).not.toBeNull());
    act(() => none.result.current.copyContext());
    expect([operationContext.mock.calls.length, none.copyText.mock.calls.length]).toEqual([0, 0]);
    none.unmount();

    const refused = setup({ operationContext: async () => { throw new FoundryRefusal('introuvable', 'OperationNotFound', []); } }, { operation: 'refunds.create' });
    await waitFor(() => expect(refused.result.current.operation).not.toBeNull());
    act(() => refused.result.current.copyContext());
    await waitFor(() => expect(refused.onRefusal).toHaveBeenCalledWith({ message: 'introuvable', reason: 'OperationNotFound', parameters: [] }));
    expect([refused.copyText.mock.calls.length, refused.result.current.contextCopied]).toEqual([0, false]);
    refused.unmount();

    const denied = setup({}, { operation: 'refunds.create', copyText: async () => { throw new Error('denied'); } });
    await waitFor(() => expect(denied.result.current.operation).not.toBeNull());
    act(() => denied.result.current.copyContext());
    await waitFor(() => expect(denied.onRefusal).toHaveBeenCalledWith({ message: 'denied' }));
    expect(denied.result.current.contextCopied).toBe(false);
    denied.unmount();
  });

  it('hands a copy the browser refuses to the shell', async () => {
    const hook = setup({}, { copyText: async () => { throw new Error('denied'); } });
    await waitFor(() => expect(hook.result.current.card).not.toBeNull());
    act(() => hook.result.current.copy());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'denied' }));
    expect(hook.result.current.copied).toBe(false);
    hook.unmount();
  });

  it('drops the answer of an operation once another is chosen', async () => {
    const first = deferred<ApiPage>();
    const operationPage = vi.fn((_name: string, operation: string) => operation === 'refunds.create' ? first.promise : Promise.resolve({ ...apiPage,
      operation: { operation: 'GET /health', key: 'GET /health', group: null, fields: [] } }));
    const hook = setup({ operationPage });
    await waitFor(() => expect(hook.result.current.card).not.toBeNull());
    act(() => hook.result.current.choose('refunds.create'));
    act(() => hook.result.current.choose('GET /health'));
    await waitFor(() => expect(hook.result.current.operation?.name).toBe('GET /health'));
    await act(async () => first.resolve(refundsPage));
    expect(hook.result.current.operation?.name).toBe('GET /health');
    hook.unmount();
  });

  it('drops a refusal that arrives after the screen is closed', async () => {
    const answer = deferred<ApiPage>();
    const hook = setup({ apiPage: () => answer.promise });
    hook.unmount();
    await act(async () => answer.reject(new FoundryRefusal('Microcks indisponible', 'MicrocksUnavailable')));
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });

  it('goes back to the catalogue', () => {
    const hook = setup();
    hook.result.current.back();
    expect(hook.onBack).toHaveBeenCalled();
    hook.unmount();
  });

  // EP-001-S24 (AC-01): the header of the API, then its tabs; « SDK » and « Changements » once app/ gives their content.
  it('heads the page with the protocol, the team and the version of the API, and offers its tabs on « Opérations »', async () => {
    const hook = setup({ apiPage: async () => ({ ...apiPage, protocol: 'REST' }) });
    expect(hook.result.current.header).toBeNull();
    expect(hook.result.current.quality).toBeNull();
    await waitFor(() => expect(hook.result.current.header).not.toBeNull());
    expect(hook.result.current.header).toEqual({ protocol: 'REST', protocolKey: 'rest', owner: 'payments-team', version: 'v2.3.0' });
    expect(hook.result.current.tabs.map(tab => tab.label)).toEqual(['Opérations', 'Exemples', 'Qualité']);
    expect(hook.result.current.tab).toBe('operations');
    expect(hook.result.current.quality).toEqual({ audit: 'pas encore audité', divergences: 'pas de trafic observé', observed: false, operations: [] });
    expect(hook.result.current.examples).toEqual([]);
    hook.unmount();
  });

  it('places « SDK » after « Exemples », as the mock-up, once app/ gives its content (EP-004-S02)', async () => {
    const hook = setup({}, { changes: true, sdk: true });
    await waitFor(() => expect(hook.result.current.header).not.toBeNull());
    expect(hook.result.current.tabs.map(tab => tab.key)).toEqual(['operations', 'examples', 'sdk', 'changes', 'quality']);
    act(() => hook.result.current.chooseTab('sdk'));
    expect(hook.result.current.tab).toBe('sdk');
    hook.unmount();
  });

  it('places « Partenaires » last, once app/ gives its content (FR-601)', async () => {
    const hook = setup({}, { changes: true, sdk: true, partners: true });
    await waitFor(() => expect(hook.result.current.header).not.toBeNull());
    expect(hook.result.current.tabs.map(tab => tab.key)).toEqual(['operations', 'examples', 'sdk', 'changes', 'quality', 'partners']);
    act(() => hook.result.current.chooseTab('partners'));
    expect(hook.result.current.tab).toBe('partners');
    hook.unmount();
  });

  it('opens on the tab asked, with « Changements », and comes back to « Opérations » once an operation is chosen', async () => {
    const hook = setup({ apiPage: async () => ({ ...apiPage, protocol: undefined }) }, { tab: 'changes', changes: true });
    await waitFor(() => expect(hook.result.current.header).not.toBeNull());
    expect(hook.result.current.header?.protocol).toBe('');
    expect(hook.result.current.tabs.map(tab => tab.key)).toEqual(['operations', 'examples', 'changes', 'quality']);
    expect(hook.result.current.tab).toBe('changes');
    act(() => hook.result.current.chooseTab('quality'));
    expect(hook.result.current.tab).toBe('quality');
    act(() => hook.result.current.choose('refunds.create'));
    expect([hook.result.current.tab, hook.result.current.chosen]).toEqual(['operations', 'refunds.create']);
    hook.unmount();
  });

  // EP-001-S24 (AC-02): the examples of every operation, as Foundry gave them with the page of the API.
  it('groups the examples Foundry gave for each operation of the API', async () => {
    const examples = refundsPage.operation!.examples!;
    const hook = setup({ apiPage: async () => ({ ...apiPage, examples: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', examples }] }) });
    await waitFor(() => expect(hook.result.current.examples).not.toEqual([]));
    expect(hook.result.current.examples.map(group => [group.operation, group.reviewed.map(line => line.name), group.automatic.map(line => line.name)]))
      .toEqual([['refunds.create', ['remboursement-total'], ['remboursement-partiel']]]);
    hook.unmount();
  });

  // A4.2 (AC-02): its page says when it was imported; an operation of it, which Foundry refuses, opens the same page.
  it('reads the four facts of an API without owner, from its page or from one of its operations', async () => {
    const stock: ApiPage = { name: 'acme-payments', version: '1.4.0', owner: { kind: 'common', teams: [] }, mockUrl: null, verifiedAt: null, stale: false, operations: [], operation: null,
      protocol: 'REST', importedAt: null };
    const operationPage = vi.fn(async () => { throw new FoundryRefusal('acme-payments has no owner', 'ApiWithoutOwner', ['acme-payments']); });
    for (const operation of [null, 'refunds.create']) {
      const hook = setup({ apiPage: async () => stock, operationPage }, { operation });
      await waitFor(() => expect(hook.result.current.unowned).toBe(hook.result.current.label('ui.catalogue.importedUnknown')));
      expect(hook.result.current.header?.version).toBe('v1.4.0');
      expect(hook.result.current.notFound).toBeNull();
      expect(hook.onRefusal).not.toHaveBeenCalled();
      hook.unmount();
    }
    const owned = setup();
    await waitFor(() => expect(owned.result.current.header).not.toBeNull());
    expect(owned.result.current.unowned).toBeNull();
    owned.unmount();
  });
});
