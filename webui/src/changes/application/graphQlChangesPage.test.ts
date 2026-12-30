// The « Changements » page of a GraphQL API, with the French labels of Foundry's message file: its operations and the types they
// use, no replay nor .NET migration command, and the subscriptions to the operations that lead to a type.
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import type { ApiChange, OperationChanges } from '../../shared/kernel/foundry';
import { aVersionComparison } from '../../testing/fakeFoundryApi';
import { messageFile } from '../../testing/messageFile';
import { comparisonBlocks, subscriptionBlock } from './changes';

// The page receives the ui.* labels alone.
const labels = Object.fromEntries(Object.entries(messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties')))
  .filter(([key]) => key.startsWith('ui.')));

const removed: ApiChange = { part: 'output', location: ['rating'], kind: 'property', value: '', sign: 'removed', verdict: 'breaking', guide: null };
const film: OperationChanges = {
  operation: 'Film', key: 'TYPE Film', changes: [removed], consumers: [], graphQl: { kind: 'type', name: 'Film', calls: ['QUERY film', 'QUERY search'], otherCalls: 0 }
};
const shop: OperationChanges = {
  operation: 'QUERY shop', key: 'QUERY shop', changes: [{ ...removed, part: '', location: [], kind: 'operation' }], consumers: [],
  graphQl: { kind: 'query', name: 'shop', calls: [], otherCalls: 0 }
};

const comparison = aVersionComparison({ state: 'merged', mergedAt: '2026-12-10T14:05:00Z', operations: [film, shop] });

describe('the « Changements » page of a GraphQL API', () => {
  it('names a type with the operations that use it, an operation by its kind, and says no team is subscribed', () => {
    const [block] = comparisonBlocks(labels, 'films-graph', [comparison], null, true);
    expect(block?.operations.map(({ operation, path, direction, consumers }) => [operation, path, direction, consumers])).toEqual([
      ['Film', null, 'type · utilisé par QUERY film, QUERY search', 'aucune équipe abonnée'],
      ['shop', null, 'requête', 'aucune équipe abonnée']]);
    expect(block?.operations.flatMap(({ rows }) => rows.map(row => [row.text, row.label]))).toEqual([['champ rating retiré', 'cassant'], ['opération retirée', 'cassant']]);
    expect(block?.migration).toBeNull();
  });

  it.each([
    ['1.0.0', false, 'v1.0.0, même version', 'Rien ne change pour les consommateurs.'],
    ['1.0.0', true, 'v1.0.0, même version', 'Aucun changement dans ce que Foundry compare.'],
    ['2.0.0', true, 'v1.0.0 → v2.0.0', 'Aucun changement dans ce que Foundry compare, hors la version.']
  ])('names once a version that stays the same, and says of no version that it changes (%s, in part: %s)', (proposedVersion, inPart, versions, note) => {
    const [block] = comparisonBlocks(labels, 'films-graph', [{ ...comparison, currentVersion: '1.0.0', proposedVersion, operations: [] }], null, inPart);
    expect([block?.versions, block?.note]).toEqual([versions, note]);
  });

  it('offers to subscribe to the operations that lead to a type, never to the type', () => {
    expect(subscriptionBlock(labels, { operations: [], mine: [{ operation: 'QUERY film', declaredAt: '2026-12-10T09:00:00Z' }] }, [comparison]).choices.map(choice => choice.operation))
      .toEqual([null, 'QUERY search', 'QUERY shop']);
  });
});
