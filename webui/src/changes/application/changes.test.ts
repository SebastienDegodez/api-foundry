import { describe, expect, it } from 'vitest';
import type { ApiChange, ChangeGuide, VersionComparison } from '../../shared/kernel/foundry';
import { aVersionComparison, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { changesContextUrl, changeText, comparisonBlocks, subscriptionBlock, verificationText, withoutComparison, migrationBlock } from './changes';

// The French labels of the page, word for word as the message file writes them.
const french = {
  'ui.catalogue.imported': 'importée le {0} à {1}',
  'ui.catalogue.importedUnknown': 'date d\'import inconnue',
  'ui.changes.versions': '{0} → {1}',
  'ui.changes.proposedBy': 'proposée par la pull request n°{0} de {1}',
  'ui.changes.merged': 'fusionnée le {0} à {1}',
  'ui.changes.compared': 'comparée le {0} à {1}',
  'ui.changes.verified': 'vérifiée le {0} à {1}',
  'ui.changes.stale': 'ancienne',
  'ui.changes.replay.opened': 'PR de rejeu ouverte le {0}',
  'ui.changes.replay.waiting.one': '{0} exemple, pas encore importé',
  'ui.changes.replay.waiting.many': '{0} exemples, pas encore importés',
  'ui.changes.replay.imported.one': '{0} exemple disponible sur le mock de la {1} depuis le {2} à {3}',
  'ui.changes.replay.imported.many': '{0} exemples disponibles sur le mock de la {1} depuis le {2} à {3}',
  'ui.changes.replay.withdrawn.one': '{0} exemple d\'opération retirée, non rejoué',
  'ui.changes.replay.withdrawn.many': '{0} exemples d\'opérations retirées, non rejoués',
  'ui.changes.samples.zero': 'aucun échantillon de trafic',
  'ui.changes.samples.one': '{0} échantillon de trafic',
  'ui.changes.samples.many': '{0} échantillons de trafic',
  'ui.changes.samples.calls.zero': '{0} appel représenté',
  'ui.changes.samples.calls.one': '{0} appel représenté',
  'ui.changes.samples.calls.many': '{0} appels représentés',
  'ui.changes.samples.at': 'le {0}',
  'ui.changes.samples.none': 'pas de trafic observé',
  'ui.changes.impact.examples.one': '{0} exemple sur {1} échoue',
  'ui.changes.impact.examples.many': '{0} exemples sur {1} échouent',
  'ui.changes.impact.samples.one': '{0} échantillon de trafic sur {1} refusé (400), représentant {2}',
  'ui.changes.impact.samples.many': '{0} échantillons de trafic sur {1} refusés (400), représentant {2}',
  'ui.changes.impact.calls.one': '{0} appel',
  'ui.changes.impact.calls.many': '{0} appels',
  'ui.changes.impact.compatible': 'compatible',
  'ui.changes.impact.notYet': 'pas encore rejoué',
  'ui.changes.impact.notYetSince': 'pas encore rejoué · PR de rejeu du {0}',
  'ui.changes.impact.at': '{0} {1}',
  'ui.changes.firstVersion': 'première version, rien à comparer · {0}',
  'ui.changes.none': 'Aucune version proposée de cette API n\'est en cours de comparaison.',
  'ui.changes.unavailable': 'Foundry n\'a pas pu classer les changements de cette version',
  'ui.changes.noChange': 'Rien ne change pour les consommateurs, hors la version.',
  'ui.changes.verdict.breaking': 'cassant',
  'ui.changes.verdict.compatible': 'compatible',
  'ui.changes.verdict.risky': 'risqué pour les clients',
  'ui.changes.change.property.request.removed': 'champ {0} retiré de la requête',
  'ui.changes.change.property.request.added': 'champ {0} ajouté à la requête',
  'ui.changes.change.property.request.added.compatible': 'champ facultatif {0} ajouté à la requête',
  'ui.changes.change.property.request.added.breaking': 'champ obligatoire {0} ajouté à la requête',
  'ui.changes.change.property.response.removed': 'champ {0} retiré de la réponse',
  'ui.changes.change.property.response.added': 'champ {0} ajouté à la réponse',
  'ui.changes.change.enum-value.request.removed': '{1} retirée de l\'énumération {0} de la requête',
  'ui.changes.change.enum-value.request.added': '{1} ajoutée à l\'énumération {0} de la requête',
  'ui.changes.change.enum-value.response.removed': '{1} retirée de l\'énumération {0} de la réponse',
  'ui.changes.change.enum-value.response.added': '{1} ajoutée à l\'énumération {0} de la réponse',
  'ui.compatibility.change.required.added': '{1} devient requis',
  'ui.compatibility.change.operation.added': 'opération ajoutée',
  'ui.changes.consumers.none': 'aucun consommateur vu dans le trafic',
  'ui.changes.consumers.seen': '{0} · vu dans le trafic',
  'ui.changes.consumers.seenSubscribed': '{0} · vu dans le trafic · abonnée',
  'ui.changes.consumers.declared': '{0} · déclarée le {1}',
  'ui.changes.subscription.wholeApi': 'toute l\'API',
  'ui.changes.subscription.mine': '{0} · déclaré le {1}',
  'ui.changes.subscription.withdraw': 'Retirer l\'abonnement',
  'ui.changes.guide.title': 'Guide de migration : {0}',
  'ui.changes.guide.stale': 'ancien',
  'ui.migrationGuides.before': 'Avant ({0})',
  'ui.migrationGuides.after': 'Après ({0})',
  'ui.migrationGuides.example': 'tiré de l\'exemple vérifié « {0} »',
  'ui.migrationGuides.removed': 'cette opération n\'existe plus dans {0}',
  'ui.migrationGuides.reviewed': 'relu par {0} le {1}',
  'ui.migrationGuides.unpublished': 'guide de migration non publié'
};

const BEFORE = 'if (order.Status == OrderStatus.PENDING) ShowSpinner();';
const AFTER = 'if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner();';
const published: ChangeGuide = {
  published: true, explanation: 'status sans PENDING', calls: { example: 'commande en attente', before: BEFORE, after: AFTER },
  reviewedBy: 'orders-team', reviewedAt: '2026-12-08T10:00:00Z', stale: false
};
const unpublished: ChangeGuide = { published: false, explanation: null, calls: null, reviewedBy: null, reviewedAt: null, stale: false };
// acme-orders v2.4.1 → v3.0.0: status loses PENDING (guide published), customerId becomes required (guide in review), and
// a new operation of tracking (compatible).
const ordersComparison = (guide = published) => aComparison({
  operations: [
    { operation: 'getOrder', key: 'GET /orders/{id}', consumers: [], changes: [
      { part: '200', location: ['body', 'status'], kind: 'enum-value', value: 'PENDING', sign: 'removed', verdict: 'breaking', guide }] },
    { operation: 'createOrder', key: 'POST /orders', consumers: [], changes: [
      { part: 'request', location: ['body', 'customerId'], kind: 'required', value: '', sign: 'added', verdict: 'breaking', guide: unpublished }] },
    { operation: 'getOrderTracking', key: 'GET /orders/{id}/tracking', consumers: [], changes: [
      { part: '', location: [], kind: 'operation', value: '', sign: 'added', verdict: 'compatible', guide: null }] }
  ]
});

const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

const aComparison = (overrides: Partial<VersionComparison> = {}) => aVersionComparison({ comparedAt: local(2026, 12, 9, 9, 50), ...overrides });

const change = (overrides: Partial<ApiChange>): ApiChange =>
  ({ part: 'request', location: ['body', 'metadata'], kind: 'property', value: '', sign: 'added', verdict: 'compatible', ...overrides });

describe('changes', () => {
  it.each([
    [change({ part: '201', location: ['body', 'reason'], sign: 'removed', verdict: 'breaking' }), 'champ reason retiré de la réponse'],
    [change({}), 'champ facultatif metadata ajouté à la requête'],
    [change({ verdict: 'breaking' }), 'champ obligatoire metadata ajouté à la requête'],
    [change({ verdict: 'risky' }), 'champ metadata ajouté à la requête'],
    [change({ sign: 'removed', verdict: 'compatible' }), 'champ metadata retiré de la requête'],
    [change({ part: '200', location: ['body', 'note'], verdict: 'compatible' }), 'champ note ajouté à la réponse'],
    [change({ part: '200', location: ['body', 'status'], kind: 'enum-value', value: 'PARTIALLY_REFUNDED', verdict: 'risky' }),
      'PARTIALLY_REFUNDED ajoutée à l\'énumération status de la réponse'],
    [change({ location: ['body', 'status'], kind: 'enum-value', value: 'PAID', sign: 'removed', verdict: 'breaking' }),
      'PAID retirée de l\'énumération status de la requête'],
    [change({ location: ['body', 'email'], kind: 'required', verdict: 'breaking' }), 'body.email devient requis']
  ])('writes the change %j as « %s »', (classified, text) => {
    expect(changeText(french, classified)).toBe(text);
  });

  it('writes each comparison: its versions, its state, its date, and each change under its operation with the verdict of the algorithm', () => {
    const [block] = comparisonBlocks(french, 'acme-payments', [aComparison()]);
    expect(block?.versions).toBe('v2.4.1 → v3.0.0');
    expect([block?.merged, block?.stateText, block?.address]).toEqual(
      [false, 'proposée par la pull request n°42 de acme/payments-contracts', 'https://github.com/acme/payments-contracts/pull/42']);
    expect(block?.compared).toBe('comparée le 2026-12-09 à 09:50');
    expect(block?.note).toBeNull();
    expect(block?.operations.map(operation => [operation.operation, operation.path, operation.rows.map(row => [row.text, row.label, row.verdict])])).toEqual([
      ['refunds.create', 'POST /refunds', [
        ['champ reason retiré de la réponse', 'cassant', 'breaking'],
        ['champ facultatif metadata ajouté à la requête', 'compatible', 'compatible']]],
      ['refunds.get', 'GET /refunds/{id}', [['PARTIALLY_REFUNDED ajoutée à l\'énumération status de la réponse', 'risqué pour les clients', 'risky']]]]);
  });

  it('names the services seen calling each changed operation, or that none was seen (AC-01, AC-04)', () => {
    const [block] = comparisonBlocks(french, 'acme-payments', [aComparison()]);
    expect(block?.operations.map(operation => [operation.operation, operation.consumers, operation.seen])).toEqual([
      ['refunds.create', 'billing-service · vu dans le trafic, checkout-service · vu dans le trafic', true],
      ['refunds.get', 'aucun consommateur vu dans le trafic', false]]);
  });

  it('writes the traffic samples of each operation the replay sampled, counts only, or « pas de trafic observé »', () => {
    const [block] = comparisonBlocks(french, 'acme-payments', [aComparison({ operations: [
      { operation: 'refunds.create', key: 'POST /refunds', changes: [], consumers: [], samples: { samples: 5, calls: 1240, sampledAt: local(2026, 12, 9, 10, 0) } },
      { operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', changes: [], consumers: [], samples: { samples: 0, calls: 0, sampledAt: local(2026, 12, 9, 10, 0) } },
      { operation: 'refunds.get', key: 'GET /refunds/{refundId}', changes: [], consumers: [] }
    ] })]);
    expect(block?.operations.map(operation => operation.samples)).toEqual([
      '5 échantillons de trafic · 1\u202F240 appels représentés · le 2026-12-09',
      'pas de trafic observé',
      null
    ]);
  });

  it.each([
    [{ samples: 1, calls: 1 }, '1 échantillon de trafic · 1 appel représenté · le 2026-12-09'],
    [{ samples: 0, calls: 12 }, 'aucun échantillon de trafic · 12 appels représentés · le 2026-12-09'],
    [{ samples: 5, calls: 1234567 }, '5 échantillons de trafic · 1\u202F234\u202F567 appels représentés · le 2026-12-09']
  ])('counts %j samples and calls in the words of the page', (counts, text) => {
    const [block] = comparisonBlocks(french, 'acme-payments', [aComparison({ operations: [
      { operation: 'refunds.create', key: 'POST /refunds', changes: [], consumers: [], samples: { ...counts, sampledAt: local(2026, 12, 9, 10, 0) } }
    ] })]);
    expect(block?.operations[0]?.samples).toBe(text);
  });

  // EP-003-S05 (FR-302, NFR-03): the column « Impact rejoué », from the replay test the team's CI launched in Microcks.
  const replayTested = { url: 'https://github.com/acme/payments-contracts/pull/43', openedAt: local(2026, 12, 10, 9, 15), examples: 61, withdrawn: 0, importedAt: null, testedAt: local(2026, 12, 11, 10, 42) };

  it('writes, beside each operation, the examples that fail and the samples refused out of those replayed, or « compatible », dated by the test (AC-01, AC-02, AC-03)', () => {
    const [block] = comparisonBlocks(french, 'acme-payments', [aComparison({ replay: replayTested, operations: [
      { operation: 'refunds.create', key: 'POST /refunds', changes: [], consumers: [],
        replayed: { examples: 61, failedExamples: 17, samples: 12, refusedSamples: 4, refusedCalls: 1530 } },
      { operation: 'refunds.get', key: 'GET /refunds/{refundId}', changes: [], consumers: [],
        replayed: { examples: 23, failedExamples: 0, samples: 6, refusedSamples: 0, refusedCalls: 0 } },
      { operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', changes: [], consumers: [], replayed: null }
    ] })]);
    expect(block?.operations.map(operation => operation.impact)).toEqual([
      '17 exemples sur 61 échouent · 4 échantillons de trafic sur 12 refusés (400), représentant 1\u202F530 appels · 2026-12-11 10:42',
      'compatible · 2026-12-11 10:42',
      'pas encore rejoué · PR de rejeu du 2026-12-10'
    ]);
  });

  it.each([
    [{ examples: 1, failedExamples: 1, samples: 0, refusedSamples: 0, refusedCalls: 0 }, '1 exemple sur 1 échoue · 2026-12-11 10:42'],
    [{ examples: 0, failedExamples: 0, samples: 3, refusedSamples: 1, refusedCalls: 1 }, '1 échantillon de trafic sur 3 refusé (400), représentant 1 appel · 2026-12-11 10:42'],
    [{ examples: 0, failedExamples: 0, samples: 3, refusedSamples: 2, refusedCalls: 0 }, '2 échantillons de trafic sur 3 refusés (400), représentant 0 appels · 2026-12-11 10:42']
  ])('counts %j in the words of the page', (replayed, text) => {
    const [block] = comparisonBlocks(french, 'acme-payments', [aComparison({ replay: replayTested, operations: [
      { operation: 'refunds.create', key: 'POST /refunds', changes: [], consumers: [], replayed }
    ] })]);
    expect(block?.operations[0]?.impact).toBe(text);
  });

  it('never says « compatible » before a replay test: « pas encore rejoué », with the date of the replay pull request when there is one (Q2)', () => {
    const counts = { examples: 23, failedExamples: 0, samples: 0, refusedSamples: 0, refusedCalls: 0 };
    const operation = { operation: 'refunds.get', key: 'GET /refunds/{refundId}', changes: [], consumers: [], replayed: counts };
    const [untested] = comparisonBlocks(french, 'acme-payments', [aComparison({ replay: { ...replayTested, testedAt: null }, operations: [operation] })]);
    const [unreplayed] = comparisonBlocks(french, 'acme-payments', [aComparison({ replay: null, operations: [operation] })]);
    expect(untested?.operations[0]?.impact).toBe('pas encore rejoué · PR de rejeu du 2026-12-10');
    expect(unreplayed?.operations[0]?.impact).toBe('pas encore rejoué');
  });

  // EP-003-S07 (FR-303, NFR-03): the teams subscribed beside the services seen, each team once, the traffic first (Q3).
  it('names the teams subscribed the traffic does not show, dated, after the services seen, those whose team is subscribed marked « abonnée »', () => {
    const subscriptions = {
      operations: [
        { key: 'POST /refunds', declared: [{ team: 'facturation', declaredAt: local(2026, 12, 11, 8, 0) }], subscribed: ['checkout-service'] },
        { key: 'GET /refunds/{id}', declared: [{ team: 'checkout-team', declaredAt: local(2026, 12, 10, 8, 0) }], subscribed: [] }
      ],
      mine: []
    };
    const [block] = comparisonBlocks(french, 'acme-payments', [aComparison()], subscriptions);
    expect(block?.operations.map(operation => [operation.consumers, operation.seen])).toEqual([
      ['billing-service · vu dans le trafic, checkout-service · vu dans le trafic · abonnée, facturation · déclarée le 2026-12-11', true],
      ['checkout-team · déclarée le 2026-12-10', true]]);
  });

  it('lists the subscriptions of the team and offers the whole API then each changed operation not yet subscribed', () => {
    const subscriptions = { operations: [], mine: [{ operation: 'refunds.create', declaredAt: local(2026, 12, 10, 8, 0) }] };
    expect(subscriptionBlock(french, subscriptions, [aComparison(), aComparison()])).toEqual({
      mine: [{ key: 'refunds.create', operation: 'refunds.create', text: 'refunds.create · déclaré le 2026-12-10',
        withdraw: 'Retirer l\'abonnement — refunds.create · déclaré le 2026-12-10' }],
      choices: [{ value: '', operation: null, label: 'toute l\'API' }, { value: 'refunds.get', operation: 'refunds.get', label: 'refunds.get' }]
    });
    const whole = subscriptionBlock(french, { operations: [], mine: [{ operation: null, declaredAt: local(2026, 12, 11, 8, 0) }] }, []);
    expect([whole.mine.map(line => [line.key, line.text]), whole.choices]).toEqual([[['', 'toute l\'API · déclaré le 2026-12-11']], []]);
  });

  it('marks a merged comparison « fusionnée le » with the date the forge gave', () => {
    const [block] = comparisonBlocks(french, 'acme-payments', [aComparison({ state: 'merged', mergedAt: local(2026, 12, 10, 14, 5) })]);
    expect([block?.merged, block?.stateText]).toEqual([true, 'fusionnée le 2026-12-10 à 14:05']);
  });

  it('names an operation without identifier by its verb and path alone', () => {
    const [block] = comparisonBlocks(french, 'acme-payments', [aComparison({ operations: [{ operation: 'POST /refunds', key: 'POST /refunds', changes: [], consumers: [] }] })]);
    expect(block?.operations.map(operation => [operation.operation, operation.path])).toEqual([['POST /refunds', null]]);
  });

  it.each([
    [{ unavailable: true, operations: [] }, 'Foundry n\'a pas pu classer les changements de cette version'],
    [{ operations: [] }, 'Rien ne change pour les consommateurs, hors la version.']
  ])('says why a comparison %j lists no change', (overrides, note) => {
    expect(comparisonBlocks(french, 'acme-payments', [aComparison(overrides)])[0]?.note).toBe(note);
  });

  it('shows no replay while no replay pull request was opened for the version', () => {
    expect(comparisonBlocks(french, 'acme-payments', [aComparison()])[0]?.replay).toBeNull();
  });

  it('shows the replay pull request, dated, with its number of examples not imported yet and its address (AC-04)', () => {
    const replay = { url: 'https://github.com/acme/payments-contracts/pull/101', openedAt: local(2026, 12, 10, 9, 15), examples: 61, withdrawn: 0, importedAt: null };
    expect(comparisonBlocks(french, 'acme-payments', [aComparison({ replay })])[0]?.replay).toEqual({
      opened: 'PR de rejeu ouverte le 2026-12-10', address: 'https://github.com/acme/payments-contracts/pull/101',
      examples: '61 exemples, pas encore importés', imported: false, withdrawn: null
    });
  });

  it('shows the examples available on the mock of the new version once imported, and those of removed operations apart (AC-03, Q1, Q4)', () => {
    const replay = { url: 'https://github.com/acme/payments-contracts/pull/101', openedAt: local(2026, 12, 10, 9, 15), examples: 61, withdrawn: 3, importedAt: local(2026, 12, 10, 11, 20) };
    const shown = comparisonBlocks(french, 'acme-payments', [aComparison({ replay })])[0]?.replay;
    expect([shown?.examples, shown?.imported, shown?.withdrawn]).toEqual([
      '61 exemples disponibles sur le mock de la v3.0.0 depuis le 2026-12-10 à 11:20', true, '3 exemples d\'opérations retirées, non rejoués']);
  });

  it.each([
    [{ verifiedAt: local(2026, 12, 20, 6, 0), stale: true }, { text: 'vérifiée le 2026-12-20 à 06:00', stale: 'ancienne' }],
    [{ verifiedAt: local(2026, 12, 20, 6, 0), stale: false }, { text: 'vérifiée le 2026-12-20 à 06:00', stale: null }],
    [{ verifiedAt: null, stale: false }, null]
  ])('dates the last verification of the page %j, « ancienne » beyond the threshold (AC-05)', (changes, shown) => {
    expect(verificationText(french, changes)).toEqual(shown);
  });

  it.each([
    [{ comparisons: [], firstVersion: true, importedAt: local(2026, 12, 1, 8, 0) }, 'première version, rien à comparer · importée le 2026-12-01 à 08:00'],
    [{ comparisons: [], firstVersion: true, importedAt: null }, 'première version, rien à comparer · date d\'import inconnue'],
    [{ comparisons: [], firstVersion: false, importedAt: null }, 'Aucune version proposée de cette API n\'est en cours de comparaison.'],
    [{ comparisons: [aComparison()], firstVersion: false, importedAt: null }, null]
  ])('says what the page %j holds without a comparison', (changes, text) => {
    expect(withoutComparison(french, changes)).toBe(text);
  });

  it('says that the versions of a gRPC service are not compared, never that nothing is', () => {
    const labels = { ...french, 'ui.changes.grpc.notCompared': 'pas encore comparées' };
    expect(withoutComparison(labels, { comparisons: [], firstVersion: false, importedAt: null, grpc: true })).toBe('pas encore comparées');
  });

  // EP-003-S09 AC-01: the guide published under its breaking change, its calls as accepted and its dated review.
  it('writes under a breaking change its guide published, the calls before and after and « relu par … le … »', () => {
    const [row] = comparisonBlocks(french, 'acme-payments', [ordersComparison()])[0]?.operations[0]?.rows ?? [];
    expect(row?.guide).toEqual({
      title: 'Guide de migration : status sans PENDING',
      before: { title: 'Avant (v2.4.1)', code: BEFORE },
      after: { title: 'Après (v3.0.0)', code: AFTER },
      removed: null,
      example: 'tiré de l\'exemple vérifié « commande en attente »',
      reviewed: 'relu par orders-team le 2026-12-08',
      stale: null
    });
    expect(row?.unpublished).toBeNull();
  });

  // AC-02, AC-03: a guide in review is « non publié », with nothing else; a compatible change has neither.
  it('says « guide de migration non publié » under a breaking change whose guide is not published, and nothing under a compatible one', () => {
    const rows = comparisonBlocks(french, 'acme-payments', [ordersComparison()])[0]?.operations.map(operation => operation.rows[0]);
    expect(rows?.map(row => [row?.text, row?.guide === null, row?.unpublished])).toEqual([
      ['PENDING retirée de l\'énumération status de la réponse', false, null],
      ['body.customerId devient requis', true, 'guide de migration non publié'],
      ['opération ajoutée', true, null]]);
  });

  // AC-04: the guide reviewed beyond the threshold of the instance is « ancien », its date shown.
  it('marks « ancien » a guide Foundry finds stale, its review date shown', () => {
    const stale = { ...published, reviewedAt: '2026-10-01T10:00:00Z', stale: true };
    const guide = comparisonBlocks(french, 'acme-payments', [ordersComparison(stale)])[0]?.operations[0]?.rows[0]?.guide;
    expect([guide?.reviewed, guide?.stale]).toEqual(['relu par orders-team le 2026-10-01', 'ancien']);
  });

  it('writes no call after for an operation removed, and no call without a verified example', () => {
    const removed = { ...published, calls: { example: 'commande en attente', before: BEFORE, after: null } };
    expect(comparisonBlocks(french, 'acme-payments', [ordersComparison(removed)])[0]?.operations[0]?.rows[0]?.guide).toMatchObject(
      { after: null, removed: 'cette opération n\'existe plus dans v3.0.0' });
    expect(comparisonBlocks(french, 'acme-payments', [ordersComparison({ ...published, calls: null })])[0]?.operations[0]?.rows[0]?.guide).toMatchObject(
      { before: null, after: null, removed: null, example: null });
  });

  it('gives the address of the page in Markdown for an agent, the name escaped', () => {
    expect(changesContextUrl(fakeFoundryApi(), 'acme orders')).toBe('http://foundry/api/portal/apis/acme%20orders/changes.md');
  });
});

// FR-505: the command foundry migrate, given only where the command line accepts it.
describe('migrationBlock', () => {
  const words = { 'ui.changes.migration.proposed': 'une fois {0} fusionnée', 'ui.changes.migration.needs.client': 'le code de {0} généré par' };
  const change = { part: 'request', location: ['body', 'customerId'], kind: 'required', value: '', sign: 'added' as const };
  const operation = (verdict: 'breaking' | 'risky' | 'compatible') =>
    ({ operation: 'orders.create', key: 'POST /orders', consumers: [], changes: [{ ...change, verdict: 'compatible' as const }, { ...change, verdict }] });

  it('aims the command at the version of the page once it is merged, and names the version the code must be of', () => {
    const block = migrationBlock(words, 'acme-orders', aVersionComparison({ state: 'merged', operations: [operation('compatible'), operation('breaking')] }));
    expect(block).toMatchObject({
      command: 'foundry migrate acme-orders --to 3.0.0',
      apply: { command: 'foundry migrate acme-orders --to 3.0.0 --apply' },
      client: { text: 'le code de v2.4.1 généré par', command: 'foundry client generate acme-orders --lang csharp' }
    });
  });

  it('gives no command for a version only proposed, which foundry migrate refuses', () => {
    expect(migrationBlock(words, 'acme-orders', aVersionComparison({ state: 'proposed' }))).toEqual({ command: null, waiting: 'une fois v3.0.0 fusionnée' });
  });

  it.each([
    ['a risky or compatible change alone', { operations: [operation('risky'), operation('compatible')] }],
    ['no change', { operations: [] }],
    ['changes that could not be classified', { operations: [], unavailable: true }]
  ])('is absent with %s', (_, overrides) => {
    expect(migrationBlock(words, 'acme-orders', aVersionComparison({ state: 'merged', ...overrides }))).toBeNull();
  });
});
