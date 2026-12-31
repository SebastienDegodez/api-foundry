// The « Changements » page of an Events API, with the French labels of Foundry's message file: the channels in place of the
// operations, no replay nor .NET migration command, and what was not compared.
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import type { ApiChange, OperationChanges } from '../../shared/kernel/foundry';
import { aVersionComparison } from '../../testing/fakeFoundryApi';
import { messageFile } from '../../testing/messageFile';
import { comparisonBlocks } from './changes';

// The page receives the ui.* labels alone.
const labels = Object.fromEntries(Object.entries(messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties')))
  .filter(([key]) => key.startsWith('ui.')));

const removed: ApiChange = { part: '', location: [], kind: 'channel', value: '', sign: 'removed', verdict: 'breaking', guide: null };
const legacy: OperationChanges = {
  operation: 'SUBSCRIBE orders/legacy', key: 'SEND orders/legacy', changes: [removed], consumers: [], channel: { address: 'orders/legacy', direction: 'sends' }
};

const block = (overrides: Parameters<typeof aVersionComparison>[0]) => comparisonBlocks(labels, 'orders-events', [aVersionComparison(overrides)], null, true)[0]!;

describe('the « Changements » page of an Events API', () => {
  it('names a channel by its address and its direction, and says no team is subscribed', () => {
    const [channel] = block({ operations: [legacy] }).operations;
    expect(channel).toMatchObject({ operation: 'orders/legacy', path: null, direction: 'l\'API envoie', consumers: 'aucune équipe abonnée' });
    expect(channel?.rows.map(row => [row.text, row.label])).toEqual([['canal retiré', 'cassant']]);
  });

  it('gives no .NET migration command, even once a breaking version is merged', () => {
    expect(block({ state: 'merged', mergedAt: '2026-12-10T14:05:00Z', operations: [legacy] }).migration).toBeNull();
  });

  it('never says that nothing changes for the consumers: only for what Foundry compares, with what it did not compare', () => {
    const silent = block({ operations: [], notCompared: { places: [{ channel: legacy.channel!, location: ['LegacyOrder', 'payload'], kind: 'format', value: 'Avro' }], others: 0 } });
    expect([silent.note, silent.notCompared]).toEqual([
      'Aucun changement dans ce que Foundry compare, hors la version.', ['orders/legacy (l\'API envoie) · LegacyOrder · contenu : écrit en Avro']]);
  });
});
