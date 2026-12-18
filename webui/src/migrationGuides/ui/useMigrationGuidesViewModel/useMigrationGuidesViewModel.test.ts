import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type MigrationGuidesReview } from '../../../shared/kernel/foundry';
import { aMigrationGuide, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useMigrationGuidesViewModel, type MigrationGuidesViewModelInput } from './useMigrationGuidesViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.changes.versions': '{0} → {1}',
  'ui.changes.verdict.breaking': 'cassant',
  'ui.compatibility.change.required.added': '{1} devient requis',
  'ui.migrationGuides.title': 'Guides de migration à relire',
  'ui.migrationGuides.publishedTitle': 'Guides de migration',
  'ui.migrationGuides.intro': 'Rien n\'est publié sans l\'accord de {0}.',
  'ui.migrationGuides.proposedExplanation': '{0} : adaptez chaque appel de {1} comme ci-dessous.',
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

  it('shows anyone else the guides published, and nothing when none is', async () => {
    const hook = setup({ migrationGuideReview: async () => ({ team: null, guides: [] }), publishedMigrationGuides: async () => ({ guides: [accepted] }) });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect([hook.result.current.title, hook.result.current.intro, hook.result.current.guides[0]?.draft]).toEqual(['Guides de migration', null, null]);
    const publishedMigrationGuides = vi.fn(async () => ({ guides: [] }));
    const none = setup({ migrationGuideReview: async () => ({ team: null, guides: [] }), publishedMigrationGuides });
    await waitFor(() => expect(publishedMigrationGuides).toHaveBeenCalledWith('acme-payments'));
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
