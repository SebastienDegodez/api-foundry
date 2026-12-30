// The « Changements » page of a gRPC service, with the French labels of Foundry's message file: its methods and the messages they use,
// what each change does to the exchanges and to the code of a client, the name of the next version, no replay nor .NET migration
// command, and the subscriptions to the methods that lead to a message.
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import type { ApiChange, OperationChanges } from '../../shared/kernel/foundry';
import { aVersionComparison } from '../../testing/fakeFoundryApi';
import { messageFile } from '../../testing/messageFile';
import { comparisonBlocks, subscriptionBlock, withoutComparison } from './changes';

// The page receives the ui.* labels alone.
const labels = Object.fromEntries(Object.entries(messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties')))
  .filter(([key]) => key.startsWith('ui.')));

const renumbered: ApiChange = {
  part: 'sent', location: ['amount'], kind: 'renumbered', value: '2 → 5', sign: 'added', verdict: 'breaking', guide: null, effects: { exchanges: 'broken', code: 'kept' }
};
const request: OperationChanges = {
  operation: 'RefundRequest', key: 'MESSAGE RefundRequest', changes: [renumbered], consumers: [],
  grpc: { kind: 'message', name: 'RefundRequest', calls: ['CreateRefund', 'PreviewRefund'], otherCalls: 0 }
};
const watch: OperationChanges = {
  operation: 'WatchRefunds', key: 'METHOD WatchRefunds', changes: [{ ...renumbered, part: '', location: [], kind: 'operation', value: '', sign: 'removed', effects: { exchanges: 'broken', code: 'changed' } }],
  consumers: [], grpc: { kind: 'method', name: 'WatchRefunds', calls: [], otherCalls: 0 }
};
const comparison = aVersionComparison({ currentVersion: 'v1', proposedVersion: 'v2', state: 'merged', mergedAt: '2026-12-10T14:05:00Z', operations: [request, watch], proposedApi: 'acme.payments.v2.RefundService' });

describe('the « Changements » page of a gRPC service', () => {
  it('names a message with the methods that use it, and says under each change what becomes of the exchanges and of the code', () => {
    const [block] = comparisonBlocks(labels, 'acme.payments.v1.RefundService', [comparison], null, true);
    expect(block?.operations.map(({ operation, path, direction, consumers }) => [operation, path, direction, consumers])).toEqual([
      ['RefundRequest', null, 'message · utilisé par CreateRefund, PreviewRefund', 'aucune équipe abonnée'],
      ['WatchRefunds', null, 'méthode', 'aucune équipe abonnée']]);
    expect(block?.operations.flatMap(({ rows }) => rows.map(row => [row.text, row.effects]))).toEqual([
      ['champ amount : le numéro change (2 → 5)', 'les échanges cassent · le code du client ne change pas'],
      ['opération retirée', 'les échanges cassent · le code du client doit changer']]);
    expect(block?.migration).toBeNull();
  });

  it('names the service the next version is, and nothing when the service keeps its name', () => {
    const blocks = comparisonBlocks(labels, 'acme.payments.v1.RefundService', [comparison, { ...comparison, currentVersion: 'v2', proposedApi: null }], null, true);
    expect(blocks.map(block => [block.versions, block.proposedApi])).toEqual([
      ['v1 → v2', 'La v2 est un autre service, acme.payments.v2.RefundService : un client n\'y passe qu\'en changeant son code.'],
      ['v2, même version', null]]);
    expect(new Set(blocks.map(block => block.key)).size).toBe(2);
  });

  it('says which other service the same pull request touches, whose comparison is not shown', () => {
    const blocks = comparisonBlocks(labels, 'acme.payments.v1.RefundService', [{ ...comparison, proposedApi: null, leftAside: 'acme.payments.v2.RefundService' }, comparison], null, true);
    expect(blocks.map(block => block.leftAside)).toEqual([
      'La même pull request touche aussi acme.payments.v2.RefundService : Foundry ne montre pas cette autre comparaison.', null]);
  });

  it('offers to subscribe to the methods that lead to a message, never to the message', () => {
    expect(subscriptionBlock(labels, { operations: [], mine: [{ operation: 'CreateRefund', declaredAt: '2026-12-10T09:00:00Z' }] }, [comparison]).choices.map(choice => choice.operation))
      .toEqual([null, 'PreviewRefund', 'WatchRefunds']);
  });

  it('says of a service no version of which is compared what it says of any API', () => {
    expect(withoutComparison(labels, { comparisons: [], firstVersion: false, importedAt: null })).toBe('Aucune version proposée de cette API n\'est en cours de comparaison.');
  });
});
