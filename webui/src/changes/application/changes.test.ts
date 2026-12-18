import { describe, expect, it } from 'vitest';
import type { ApiChange, VersionComparison } from '../../shared/kernel/foundry';
import { aVersionComparison } from '../../testing/fakeFoundryApi';
import { changeText, comparisonBlocks, verificationText, withoutComparison } from './changes';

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
  'ui.changes.consumers.none': 'aucun consommateur vu dans le trafic'
};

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
    const [block] = comparisonBlocks(french, [aComparison()]);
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
    const [block] = comparisonBlocks(french, [aComparison()]);
    expect(block?.operations.map(operation => [operation.operation, operation.consumers, operation.seen])).toEqual([
      ['refunds.create', 'billing-service, checkout-service', true],
      ['refunds.get', 'aucun consommateur vu dans le trafic', false]]);
  });

  it('marks a merged comparison « fusionnée le » with the date the forge gave', () => {
    const [block] = comparisonBlocks(french, [aComparison({ state: 'merged', mergedAt: local(2026, 12, 10, 14, 5) })]);
    expect([block?.merged, block?.stateText]).toEqual([true, 'fusionnée le 2026-12-10 à 14:05']);
  });

  it('names an operation without identifier by its verb and path alone', () => {
    const [block] = comparisonBlocks(french, [aComparison({ operations: [{ operation: 'POST /refunds', key: 'POST /refunds', changes: [], consumers: [] }] })]);
    expect(block?.operations.map(operation => [operation.operation, operation.path])).toEqual([['POST /refunds', null]]);
  });

  it.each([
    [{ unavailable: true, operations: [] }, 'Foundry n\'a pas pu classer les changements de cette version'],
    [{ operations: [] }, 'Rien ne change pour les consommateurs, hors la version.']
  ])('says why a comparison %j lists no change', (overrides, note) => {
    expect(comparisonBlocks(french, [aComparison(overrides)])[0]?.note).toBe(note);
  });

  it('shows no replay while no replay pull request was opened for the version', () => {
    expect(comparisonBlocks(french, [aComparison()])[0]?.replay).toBeNull();
  });

  it('shows the replay pull request, dated, with its number of examples not imported yet and its address (AC-04)', () => {
    const replay = { url: 'https://github.com/acme/payments-contracts/pull/101', openedAt: local(2026, 12, 10, 9, 15), examples: 61, withdrawn: 0, importedAt: null };
    expect(comparisonBlocks(french, [aComparison({ replay })])[0]?.replay).toEqual({
      opened: 'PR de rejeu ouverte le 2026-12-10', address: 'https://github.com/acme/payments-contracts/pull/101',
      examples: '61 exemples, pas encore importés', imported: false, withdrawn: null
    });
  });

  it('shows the examples available on the mock of the new version once imported, and those of removed operations apart (AC-03, Q1, Q4)', () => {
    const replay = { url: 'https://github.com/acme/payments-contracts/pull/101', openedAt: local(2026, 12, 10, 9, 15), examples: 61, withdrawn: 3, importedAt: local(2026, 12, 10, 11, 20) };
    const shown = comparisonBlocks(french, [aComparison({ replay })])[0]?.replay;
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
});
