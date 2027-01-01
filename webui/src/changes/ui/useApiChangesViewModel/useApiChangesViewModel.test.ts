import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiChanges, type ApiSubscriptions } from '../../../shared/kernel/foundry';
import { aVersionComparison, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useApiChangesViewModel, type ApiChangesViewModelInput } from './useApiChangesViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.catalogue.imported': 'importée le {0} à {1}',
  'ui.changes.versions': '{0} → {1}',
  'ui.changes.proposedBy': 'proposée par la pull request n°{0} de {1}',
  'ui.changes.compared': 'comparée le {0} à {1}',
  'ui.changes.verified': 'vérifiée le {0} à {1}',
  'ui.changes.stale': 'ancienne',
  'ui.changes.replay.opened': 'PR de rejeu ouverte le {0}',
  'ui.changes.replay.waiting.many': '{0} exemples, pas encore importés',
  'ui.changes.firstVersion': 'première version, rien à comparer · {0}',
  'ui.changes.none': 'Aucune version proposée de cette API n\'est en cours de comparaison.',
  'ui.changes.verdict.breaking': 'cassant',
  'ui.changes.verdict.compatible': 'compatible',
  'ui.changes.verdict.risky': 'risqué pour les clients',
  'ui.changes.change.property.request.added.compatible': 'champ facultatif {0} ajouté à la requête',
  'ui.changes.change.property.response.removed': 'champ {0} retiré de la réponse',
  'ui.changes.change.enum-value.response.added': '{1} ajoutée à l\'énumération {0} de la réponse',
  'ui.changes.consumers.seen': '{0} · vu dans le trafic',
  'ui.changes.consumers.declared': '{0} · déclarée le {1}',
  'ui.changes.subscription.wholeApi': 'toute l\'API',
  'ui.changes.subscription.mine': '{0} · déclaré le {1}'
};

const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

const page: ApiChanges = {
  comparisons: [aVersionComparison({ comparedAt: local(2026, 12, 9, 9, 50) })], firstVersion: false, importedAt: null, verifiedAt: null, stale: false
};

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const onBack = vi.fn();
  const api = fakeFoundryApi({ apiChanges: async () => page, ...overrides });
  const hook = renderHook((props: Partial<ApiChangesViewModelInput>) =>
    useApiChangesViewModel({ api, name: 'acme-payments', labels, onRefusal, onBack, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal, onBack };
}

describe('useApiChangesViewModel', () => {
  it('shows no comparison until Foundry answers', () => {
    const hook = setup({ apiChanges: () => new Promise(() => {}) });
    expect([hook.result.current.comparisons, hook.result.current.empty]).toEqual([null, null]);
    expect(hook.result.current.name).toBe('acme-payments');
    hook.unmount();
  });

  it('reads the page of the API opened and writes each change under its operation with the verdict Foundry kept', async () => {
    const apiChanges = vi.fn(async () => page);
    const hook = setup({ apiChanges });
    await waitFor(() => expect(hook.result.current.comparisons).not.toBeNull());
    expect(apiChanges).toHaveBeenCalledWith('acme-payments');
    const [comparison] = hook.result.current.comparisons ?? [];
    expect([comparison?.versions, comparison?.compared]).toEqual(['v2.4.1 → v3.0.0', 'comparée le 2026-12-09 à 09:50']);
    expect(comparison?.operations[0]?.rows.map(row => `${row.text} : ${row.label}`)).toEqual([
      'champ reason retiré de la réponse : cassant',
      'champ facultatif metadata ajouté à la requête : compatible']);
    expect(comparison?.operations[1]?.rows.map(row => `${row.text} : ${row.label}`)).toEqual([
      'PARTIALLY_REFUNDED ajoutée à l\'énumération status de la réponse : risqué pour les clients']);
    expect(hook.result.current.empty).toBeNull();
    hook.unmount();
  });

  it('says « première version, rien à comparer », dated by its import', async () => {
    const hook = setup({ apiChanges: async () => ({ comparisons: [], firstVersion: true, importedAt: local(2026, 12, 1, 8, 0), verifiedAt: null, stale: false }) });
    await waitFor(() => expect(hook.result.current.empty).toBe('première version, rien à comparer · importée le 2026-12-01 à 08:00'));
    expect(hook.result.current.comparisons).toEqual([]);
    hook.unmount();
  });

  it('shows the replay pull request of the version and the date of the last verification, « ancienne » beyond the threshold', async () => {
    const replay = { url: 'https://github.com/acme/payments-contracts/pull/101', openedAt: local(2026, 12, 10, 9, 15), examples: 61, withdrawn: 0, importedAt: null };
    const hook = setup({ apiChanges: async () => ({ ...page, comparisons: [aVersionComparison({ replay })], verifiedAt: local(2026, 12, 20, 6, 0), stale: true }) });
    await waitFor(() => expect(hook.result.current.comparisons).not.toBeNull());
    const shown = hook.result.current.comparisons?.[0]?.replay;
    expect([shown?.opened, shown?.examples, shown?.address]).toEqual(
      ['PR de rejeu ouverte le 2026-12-10', '61 exemples, pas encore importés', 'https://github.com/acme/payments-contracts/pull/101']);
    expect(hook.result.current.verification).toEqual({ text: 'vérifiée le 2026-12-20 à 06:00', stale: 'ancienne' });
    hook.unmount();
  });

  it('gives the address of the page in Markdown for an agent (FR-201)', () => {
    const hook = setup({});
    expect(hook.result.current.contextUrl).toBe('http://foundry/api/portal/apis/acme-payments/changes.md');
    hook.unmount();
  });

  it('goes back to the catalogue', () => {
    const hook = setup();
    hook.result.current.back();
    expect(hook.onBack).toHaveBeenCalled();
    hook.unmount();
  });

  it('reports the refusal of the reading to the shell', async () => {
    const refusal = new FoundryRefusal('Sign in', 'NotSignedIn');
    const hook = setup({ apiChanges: async () => { throw refusal; } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'Sign in', reason: 'NotSignedIn' })));
    expect(hook.result.current.comparisons).toBeNull();
    hook.unmount();
  });

  it('ignores an answer that comes after the screen was left', async () => {
    const late = deferred<ApiChanges>();
    const refused = deferred<ApiChanges>();
    const hook = setup({ apiChanges: () => late.promise });
    const other = setup({ apiChanges: () => refused.promise });
    hook.unmount();
    other.unmount();
    late.resolve(page);
    refused.reject(new Error('late'));
    await Promise.resolve();
    expect(hook.result.current.comparisons).toBeNull();
    expect(other.onRefusal).not.toHaveBeenCalled();
  });

  it('starts again for another API and drops the answer of the first', async () => {
    const first = deferred<ApiChanges>();
    const apiChanges = vi.fn((name: string) => (name === 'acme-payments' ? first.promise : Promise.resolve({ comparisons: [], firstVersion: false, importedAt: null, verifiedAt: null, stale: false })));
    const hook = setup({ apiChanges });
    hook.rerender({ name: 'acme-orders' });
    await waitFor(() => expect(hook.result.current.comparisons).toEqual([]));
    expect(apiChanges).toHaveBeenLastCalledWith('acme-orders');
    await act(async () => {
      first.resolve(page);
    });
    expect(hook.result.current.comparisons).toEqual([]);
    expect(hook.result.current.name).toBe('acme-orders');
    hook.unmount();
  });

  // EP-003-S07 (FR-303): the subscriptions of the team, read on their own, beside the consumers of each operation.
  it('adds the teams subscribed to the column and offers the subscription of the team once both are read', async () => {
    const subscriptions: ApiSubscriptions = {
      operations: [{ key: 'POST /refunds', declared: [{ team: 'checkout-team', declaredAt: local(2026, 12, 10, 8, 0) }], subscribed: [] }],
      mine: []
    };
    const apiSubscriptions = vi.fn(async () => subscriptions);
    const hook = setup({ apiSubscriptions });
    await waitFor(() => expect(hook.result.current.subscription).not.toBeNull());
    expect(apiSubscriptions).toHaveBeenCalledWith('acme-payments');
    expect(hook.result.current.comparisons?.[0]?.operations[0]?.consumers).toContain('checkout-team · déclarée le 2026-12-10');
    expect(hook.result.current.subscription?.choices.map(choice => choice.label)).toEqual(['toute l\'API', 'refunds.create', 'refunds.get']);
    hook.unmount();
  });

  it('leaves the page shown without subscriptions that cannot be read', async () => {
    const hook = setup({ apiSubscriptions: async () => { throw new FoundryRefusal('Down', 'Unavailable'); } });
    await waitFor(() => expect(hook.result.current.comparisons).not.toBeNull());
    expect(hook.result.current.subscription).toBeNull();
    expect(hook.onRefusal).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('declares the subject chosen, then shows the subscriptions Foundry answers', async () => {
    const declared: ApiSubscriptions = { operations: [], mine: [{ operation: 'refunds.get', declaredAt: local(2026, 12, 10, 8, 0) }] };
    const declareSubscription = vi.fn(async () => declared);
    const hook = setup({ declareSubscription });
    await waitFor(() => expect(hook.result.current.subscription).not.toBeNull());
    act(() => hook.result.current.choose('refunds.get'));
    expect(hook.result.current.chosen).toBe('refunds.get');
    await act(async () => hook.result.current.declare());
    expect(declareSubscription).toHaveBeenCalledWith('acme-payments', 'refunds.get');
    await waitFor(() => expect(hook.result.current.subscription?.mine.map(line => line.text)).toEqual(['refunds.get · déclaré le 2026-12-10']));
    expect([hook.result.current.chosen, hook.result.current.busy]).toEqual(['', false]);
    hook.unmount();
  });

  it('declares the whole API by default, withdraws a subscription, and reports a refusal to the shell', async () => {
    const declareSubscription = vi.fn(async () => ({ operations: [], mine: [] }));
    const refusal = new FoundryRefusal('Unreadable', 'TeamFolderUnreadable');
    const withdrawSubscription = vi.fn(async () => { throw refusal; });
    const hook = setup({ declareSubscription, withdrawSubscription });
    await waitFor(() => expect(hook.result.current.subscription).not.toBeNull());
    await act(async () => hook.result.current.declare());
    expect(declareSubscription).toHaveBeenCalledWith('acme-payments', null);
    await act(async () => hook.result.current.withdraw('refunds.create'));
    expect(withdrawSubscription).toHaveBeenCalledWith('acme-payments', 'refunds.create');
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'TeamFolderUnreadable' })));
    expect(hook.result.current.busy).toBe(false);
    hook.unmount();
  });

  // EP-005-S10 (FR-505): the migration command of a comparison, copied as it is.
  describe('the migration command', () => {
    const merged = (number: number, version: string) => aVersionComparison({
      state: 'merged', proposedVersion: version, pullRequest: { repository: 'acme/payments-contracts', number, url: 'https://github.com/x', head: 'a' }
    });
    const two: ApiChanges = { ...page, comparisons: [merged(42, '3.0.0'), merged(43, '4.0.0'), aVersionComparison()] };

    it('is copied as it is, and the comparison it is of is told', async () => {
      const copyText = vi.fn(async () => undefined);
      const hook = setup({ apiChanges: async () => two });
      hook.rerender({ copyText });
      await waitFor(() => expect(hook.result.current.comparisons).toHaveLength(3));
      expect(hook.result.current.copied).toBeNull();
      await act(async () => hook.result.current.copy(hook.result.current.comparisons![1]!, 'list'));
      expect(copyText).toHaveBeenCalledWith('foundry migrate acme-payments --to 4.0.0');
      expect(hook.result.current.copied).toEqual({ key: 'acme/payments-contracts 43', which: 'list' });
      await act(async () => hook.result.current.copy(hook.result.current.comparisons![2]!, 'list'));
      expect(copyText).toHaveBeenCalledOnce();
      hook.rerender({ copyText, name: 'acme-orders' });
      expect(hook.result.current.copied).toBeNull();
      hook.unmount();
    });

    it('is copied with --apply when that one is asked', async () => {
      const copyText = vi.fn(async () => undefined);
      const hook = setup({ apiChanges: async () => two });
      hook.rerender({ copyText });
      await waitFor(() => expect(hook.result.current.comparisons).toHaveLength(3));
      await act(async () => hook.result.current.copy(hook.result.current.comparisons![0]!, 'apply'));
      expect(copyText).toHaveBeenCalledExactlyOnceWith('foundry migrate acme-payments --to 3.0.0 --apply');
      expect(hook.result.current.copied).toEqual({ key: 'acme/payments-contracts 42', which: 'apply' });
      hook.unmount();
    });

    it('reports a clipboard the browser refuses', async () => {
      const hook = setup({ apiChanges: async () => two });
      hook.rerender({ copyText: async () => { throw new Error('denied'); } });
      await waitFor(() => expect(hook.result.current.comparisons).not.toBeNull());
      await act(async () => hook.result.current.copy(hook.result.current.comparisons![0]!, 'list'));
      expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'denied' }));
      expect(hook.result.current.copied).toBeNull();
      hook.unmount();
    });

    // The live region empties before each copy: a second one that succeeds is announced, one that fails is not told copied.
    it('forgets the last copy as soon as another is asked', async () => {
      const second = deferred<void>();
      const copies = [Promise.resolve(), second.promise, Promise.resolve()];
      const hook = setup({ apiChanges: async () => two });
      hook.rerender({ copyText: () => copies.shift()! });
      await waitFor(() => expect(hook.result.current.comparisons).not.toBeNull());
      const copy = () => hook.result.current.copy(hook.result.current.comparisons![0]!, 'list');
      await act(async () => copy());
      expect(hook.result.current.copied).toEqual({ key: 'acme/payments-contracts 42', which: 'list' });
      act(copy);
      expect(hook.result.current.copied).toBeNull();
      await act(async () => second.reject(new Error('denied')));
      expect(hook.result.current.copied).toBeNull();
      expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'denied' }));
      await act(async () => copy());
      expect(hook.result.current.copied).toEqual({ key: 'acme/payments-contracts 42', which: 'list' });
      hook.unmount();
    });

    it('says nothing of a copy that ends after the page of another API is open', async () => {
      const late = [deferred<void>(), deferred<void>()];
      const copies = [...late];
      const hook = setup({ apiChanges: async () => two });
      const copyText = () => copies.shift()!.promise;
      hook.rerender({ copyText });
      await waitFor(() => expect(hook.result.current.comparisons).not.toBeNull());
      act(() => {
        hook.result.current.copy(hook.result.current.comparisons![0]!, 'list');
        hook.result.current.copy(hook.result.current.comparisons![1]!, 'list');
      });
      hook.rerender({ copyText, name: 'acme-orders' });
      await act(async () => {
        late[0]!.resolve();
        late[1]!.reject(new Error('denied'));
      });
      expect([hook.result.current.copied, hook.onRefusal.mock.calls]).toEqual([null, []]);
      hook.unmount();
    });
  });

  it('heads the table by its channels for an Events API, says what Foundry compares, and shows no replayed impact', async () => {
    const hook = setup({ apiChanges: async () => ({ ...page, events: true }) });
    await waitFor(() => expect(hook.result.current.comparisons).toHaveLength(1));
    expect([hook.result.current.operationHead, hook.result.current.impactHead, hook.result.current.scope]).toEqual(['ui.changes.event.channel', null, 'ui.changes.event.scope']);
  });

  it('heads the table by its operations and its types for a GraphQL API, says what Foundry compares, and shows no replayed impact', async () => {
    const hook = setup({ apiChanges: async () => ({ ...page, events: false, graphQl: true }) });
    await waitFor(() => expect(hook.result.current.comparisons).toHaveLength(1));
    expect([hook.result.current.operationHead, hook.result.current.impactHead, hook.result.current.scope]).toEqual(['ui.changes.graphql.element', null, 'ui.changes.graphql.scope']);
  });

  it('heads the table by its methods and its messages for a gRPC service, says what Foundry compares, and shows no replayed impact', async () => {
    const hook = setup({ apiChanges: async () => ({ ...page, events: false, graphQl: false, grpc: true }) });
    await waitFor(() => expect(hook.result.current.comparisons).toHaveLength(1));
    expect([hook.result.current.operationHead, hook.result.current.impactHead, hook.result.current.scope]).toEqual(['ui.changes.grpc.element', null, 'ui.changes.grpc.scope']);
  });

  it('keeps the operations and the replayed impact of a REST API, and says nothing of channels', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.comparisons).toHaveLength(1));
    expect([hook.result.current.operationHead, hook.result.current.impactHead, hook.result.current.scope]).toEqual(['ui.changes.operation', 'ui.changes.impact.column', null]);
  });
});
