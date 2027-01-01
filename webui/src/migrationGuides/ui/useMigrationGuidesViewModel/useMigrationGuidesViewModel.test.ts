import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type MigrationGuidesReview } from '../../../shared/kernel/foundry';
import { aMigrationGuide, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useMigrationGuidesViewModel, type MigrationGuidesViewModelInput } from './useMigrationGuidesViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.changes.versions': '{0} → {1}',
  'ui.changes.versions.same': '{0}, même version',
  'ui.changes.verdict.breaking': 'cassant',
  'ui.compatibility.change.required.added': '{1} devient requis',
  'ui.migrationGuides.title': 'Guides de migration à relire',
  'ui.migrationGuides.intro': 'Rien n\'est publié sans l\'accord de {0}.',
  'ui.migrationGuides.proposedExplanation': '{0} : adaptez chaque appel de {1} comme ci-dessous.',
  'ui.changes.event.channel.removed': 'canal retiré',
  'ui.migrationGuides.event.intro': 'Aucun code pour un canal, rien sans {0}.',
  'ui.migrationGuides.event.example': 'sans exemple de code',
  'ui.migrationGuides.event.proposedExplanation': '{0} ({1}) : adaptez votre code avant de passer à {2}.',
  'ui.changes.graphql.property.removed': '{0} retiré',
  'ui.changes.graphql.field': 'champ {0}',
  'ui.migrationGuides.graphql.intro': 'Aucun code pour GraphQL, rien sans {0}.',
  'ui.migrationGuides.graphql.example': 'sans exemple GraphQL',
  'ui.migrationGuides.graphql.proposedExplanation': '{0} ({1}) : adaptez votre code avant ce changement.',
  'ui.migrationGuides.grpc.intro': 'Aucun code pour gRPC, rien sans {0}.',
  'ui.migrationGuides.grpc.example': 'sans exemple gRPC',
  'ui.migrationGuides.grpc.proposedExplanation': '{0} ({1}) : adaptez vos appels avant ce changement.',
  'ui.migrationGuides.reviewed': 'relu par {0} le {1}',
  'ui.migrationGuides.published': 'publié'
};

const review: MigrationGuidesReview = { team: 'payments-team', guides: [aMigrationGuide()] };
const accepted = aMigrationGuide({ state: 'accepted', explanation: '« reason » est obligatoire.', reviewedBy: 'payments-team', reviewedAt: '2026-12-10T09:00:00Z' });

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ migrationGuideReview: async () => review, ...overrides });
  const hook = renderHook((props: Partial<MigrationGuidesViewModelInput>) =>
    useMigrationGuidesViewModel({ api, name: 'acme-payments', labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal };
}

describe('useMigrationGuidesViewModel', () => {
  it('shows nothing until Foundry answers', () => {
    const hook = setup({ migrationGuideReview: () => new Promise(() => {}) });
    expect(hook.result.current.shown).toBe(false);
    hook.unmount();
  });

  it('gives the owner team each guide proposed with its explanation to correct, prefilled from the change', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect([hook.result.current.title, hook.result.current.intro]).toEqual(['Guides de migration à relire', 'Rien n\'est publié sans l\'accord de payments-team.']);
    const [guide] = hook.result.current.guides;
    expect([guide?.draft, guide?.canAccept]).toEqual(['body.reason devient requis : adaptez chaque appel de refunds.create comme ci-dessous.', true]);
    act(() => hook.result.current.edit(guide!.id, '   '));
    expect(hook.result.current.guides[0]?.canAccept).toBe(false);
  });

  it('asks no call of the guide of a channel: its explanation says what to change', async () => {
    const channel = aMigrationGuide({
      operation: 'SUBSCRIBE orders/legacy', key: 'SEND orders/legacy', proposedVersion: '2.0.0', calls: null,
      change: { part: '', location: [], kind: 'channel', value: '', sign: 'removed', verdict: 'breaking' }
    });
    const hook = setup({ migrationGuideReview: async () => ({ team: 'orders-team', guides: [channel] }) });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    const [guide] = hook.result.current.guides;
    expect([hook.result.current.intro, guide?.example, guide?.path, guide?.draft]).toEqual([
      'Aucun code pour un canal, rien sans orders-team.', 'sans exemple de code', null, 'canal retiré (SUBSCRIBE orders/legacy) : adaptez votre code avant de passer à v2.0.0.']);
  });

  it('asks no call of the guide of a type of a GraphQL API either', async () => {
    const type = aMigrationGuide({
      operation: 'Film', key: 'TYPE Film', currentVersion: '1.0.0', proposedVersion: '1.0.0', calls: null,
      change: { part: 'output', location: ['rating'], kind: 'property', value: '', sign: 'removed', verdict: 'breaking' }
    });
    const hook = setup({ migrationGuideReview: async () => ({ team: 'films-team', guides: [type] }) });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    const [guide] = hook.result.current.guides;
    expect([hook.result.current.intro, guide?.versions, guide?.example, guide?.path, guide?.draft]).toEqual([
      'Aucun code pour GraphQL, rien sans films-team.', 'v1.0.0, même version', 'sans exemple GraphQL', null, 'champ rating retiré (Film) : adaptez votre code avant ce changement.']);
  });

  it('asks no call of the guide of a message or of a method of a gRPC service either', async () => {
    const method = aMigrationGuide({
      operation: 'WatchRefunds', key: 'METHOD WatchRefunds', calls: null, change: { part: '', location: [], kind: 'operation', value: '', sign: 'removed', verdict: 'breaking' }
    });
    const hook = setup({ migrationGuideReview: async () => ({ team: 'payments-team', guides: [method] }) });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    const [guide] = hook.result.current.guides;
    expect([hook.result.current.intro, guide?.example, guide?.path, guide?.draft]).toEqual([
      'Aucun code pour gRPC, rien sans payments-team.', 'sans exemple gRPC', null, `${guide?.change} (WatchRefunds) : adaptez vos appels avant ce changement.`]);
  });

  it('accepts a guide with the explanation as corrected, and shows the review Foundry answers', async () => {
    const acceptMigrationGuide = vi.fn(async () => ({ team: 'payments-team', guides: [accepted] }));
    const hook = setup({ acceptMigrationGuide });
    await waitFor(() => expect(hook.result.current.guides).toHaveLength(1));
    act(() => hook.result.current.edit('3f9c2a71b04e8d15', ' « reason » est obligatoire. '));
    act(() => hook.result.current.accept('3f9c2a71b04e8d15'));
    await waitFor(() => expect(hook.result.current.guides[0]?.state).toBe('accepted'));
    expect(acceptMigrationGuide).toHaveBeenCalledWith('acme-payments', '3f9c2a71b04e8d15', '« reason » est obligatoire.');
    expect([hook.result.current.guides[0]?.draft, hook.result.current.guides[0]?.explanation]).toEqual([null, '« reason » est obligatoire.']);
    expect(hook.result.current.guides[0]?.reviewed).toMatch(/^relu par payments-team le 2026-12-1[01]$/);
  });

  it('rejects a guide, and tells a refusal to the shell', async () => {
    const refusal = new FoundryRefusal('Conflict', 'MigrationGuideAlreadyReviewed', ['acme-payments', '3f9c2a71b04e8d15']);
    const rejectMigrationGuide = vi.fn(async () => { throw refusal; });
    const hook = setup({ rejectMigrationGuide });
    await waitFor(() => expect(hook.result.current.guides).toHaveLength(1));
    act(() => hook.result.current.reject('3f9c2a71b04e8d15'));
    await waitFor(() => expect(hook.onRefusal).toHaveBeenLastCalledWith(expect.objectContaining({ reason: 'MigrationGuideAlreadyReviewed' })));
    expect([rejectMigrationGuide.mock.calls.length, hook.result.current.guides[0]?.busy]).toEqual([1, false]);
  });

  // EP-003-S09: anyone else reads each guide published under its change, on the « Changements » page itself.
  it('shows nothing to anyone else, who belongs to no owner team', async () => {
    const migrationGuideReview = vi.fn(async () => ({ team: null, guides: [] }));
    const none = setup({ migrationGuideReview });
    await waitFor(() => expect(migrationGuideReview).toHaveBeenCalledWith('acme-payments'));
    await act(async () => {});
    expect(none.result.current.shown).toBe(false);
  });

  it('drops an answer that arrives after another API is opened', async () => {
    let answer!: (review: MigrationGuidesReview) => void;
    const first = new Promise<MigrationGuidesReview>(resolve => { answer = resolve; });
    const hook = setup({ migrationGuideReview: name => (name === 'acme-payments' ? first : Promise.resolve({ team: null, guides: [] })) });
    hook.rerender({ name: 'acme-orders' });
    await act(async () => answer(review));
    expect(hook.result.current.shown).toBe(false);
  });
});
