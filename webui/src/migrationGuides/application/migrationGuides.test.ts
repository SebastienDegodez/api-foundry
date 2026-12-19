import { describe, expect, it } from 'vitest';
import { aMigrationGuide, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { acceptable, acceptMigrationGuide, guideCards, readMigrationGuides, rejectMigrationGuide } from './migrationGuides';

// The French labels of the guides, word for word as the message file writes them.
const french = {
  'ui.changes.versions': '{0} → {1}',
  'ui.changes.verdict.breaking': 'cassant',
  'ui.compatibility.change.required.added': '{1} devient requis',
  'ui.changes.change.operation.response.removed': 'opération retirée',
  'ui.migrationGuides.deterministic': 'proposé par Foundry, rédigé sans IA',
  'ui.migrationGuides.before': 'Avant ({0})',
  'ui.migrationGuides.after': 'Après ({0})',
  'ui.migrationGuides.example': 'tiré de l\'exemple vérifié « {0} »',
  'ui.migrationGuides.noExample': 'aucun exemple vérifié pour illustrer ce changement',
  'ui.migrationGuides.removed': 'cette opération n\'existe plus dans {0}',
  'ui.migrationGuides.proposedExplanation': '{0} : adaptez chaque appel de {1} comme ci-dessous.',
  'ui.migrationGuides.reviewed': 'relu par {0} le {1}',
  'ui.migrationGuides.rejected': 'rejeté par {0} le {1}',
  'ui.migrationGuides.published': 'publié',
  'ui.migrationGuides.unpublished': 'guide de migration non publié'
};

const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

describe('migrationGuides', () => {
  it('writes a proposed guide: its change, its verdict, its origin, its example and its calls before and after as Foundry wrote them', () => {
    const [card] = guideCards(french, [aMigrationGuide()]);
    expect(card).toMatchObject({
      operation: 'refunds.create', path: 'POST /payments/{paymentId}/refunds', versions: 'v2.4.1 → v3.0.0',
      change: 'body.reason devient requis', verdict: 'cassant', origin: 'proposé par Foundry, rédigé sans IA',
      example: 'tiré de l\'exemple vérifié « remboursement partiel »', removed: null, state: 'proposed',
      proposedExplanation: 'body.reason devient requis : adaptez chaque appel de refunds.create comme ci-dessous.',
      explanation: null, reviewed: null, publication: null
    });
    expect([card?.before?.title, card?.after?.title]).toEqual(['Avant (v2.4.1)', 'Après (v3.0.0)']);
    expect(card?.after?.code).toContain('Reason = "duplicate",');
  });

  it('says that no verified example illustrates a change, and shows no call (Q3)', () => {
    const [card] = guideCards(french, [aMigrationGuide({ calls: null })]);
    expect([card?.example, card?.before, card?.after, card?.removed]).toEqual(['aucun exemple vérifié pour illustrer ce changement', null, null, null]);
  });

  it('shows the call before alone for an operation removed', () => {
    const [card] = guideCards(french, [aMigrationGuide({ calls: { example: 'annulation', before: 'await x;', after: null } })]);
    expect([card?.before?.code, card?.after, card?.removed]).toEqual(['await x;', null, 'cette opération n\'existe plus dans v3.0.0']);
  });

  it.each([
    ['accepted' as const, 'relu par payments-team le 2026-12-10', 'publié'],
    ['rejected' as const, 'rejeté par payments-team le 2026-12-10', 'guide de migration non publié']
  ])('writes who reviewed a guide %s and on which day, and whether it is published', (state, reviewed, publication) => {
    const [card] = guideCards(french, [aMigrationGuide({ state, reviewedBy: 'payments-team', reviewedAt: local(2026, 12, 10, 9, 0) })]);
    expect([card?.reviewed, card?.publication]).toEqual([reviewed, publication]);
  });

  it('names an operation without identifier by its verb and path alone', () => {
    expect(guideCards(french, [aMigrationGuide({ operation: 'POST /refunds', key: 'POST /refunds' })])[0]?.path).toBeNull();
  });

  // EP-003-S09: anyone else reads each guide published under its change, on the « Changements » page itself.
  it('reads the review of the owner team the person belongs to, and nothing to review for anyone else', async () => {
    const review = { team: 'payments-team', guides: [aMigrationGuide()] };
    expect(await readMigrationGuides(fakeFoundryApi({ migrationGuideReview: async () => review }), 'acme-payments')).toEqual(review);
    expect(await readMigrationGuides(fakeFoundryApi({ migrationGuideReview: async () => ({ team: null, guides: [] }) }), 'acme-payments'))
      .toEqual({ team: null, guides: [] });
  });

  it('accepts a guide with its explanation trimmed, and rejects one', async () => {
    const asked: unknown[][] = [];
    const api = fakeFoundryApi({
      acceptMigrationGuide: async (...args) => (asked.push(['accept', ...args]), { team: 'payments-team', guides: [] }),
      rejectMigrationGuide: async (...args) => (asked.push(['reject', ...args]), { team: 'payments-team', guides: [] })
    });
    await acceptMigrationGuide(api, 'acme-payments', '3f9c', '  « reason » est obligatoire.  ');
    await rejectMigrationGuide(api, 'acme-payments', '9d41');
    expect(asked).toEqual([['accept', 'acme-payments', '3f9c', '« reason » est obligatoire.'], ['reject', 'acme-payments', '9d41']]);
  });

  it.each([['', false], ['   ', false], ['ok', true], ['x'.repeat(4000), true], ['x'.repeat(4001), false]])(
    'accepts an explanation %j only between 1 and 4000 characters once trimmed', (text, expected) => {
      expect(acceptable(text)).toBe(expected);
    });
});
