import { describe, expect, it } from 'vitest';
import type { OpenProposals } from '../../shared/kernel/foundry';
import { labelOf } from '../../shared/kernel/labels';
import { NO_FINDINGS_READ, waitingOf, type WaitingFindings } from './waiting';

const labels = {
  'ui.overview.findings.one': '1 finding to handle', 'ui.overview.findings.many': '{0} findings to handle',
  'ui.overview.findings.none': 'No finding to handle', 'ui.overview.findings.partial': 'Some are missing',
  'ui.overview.findings.unread': 'The findings could not be read', 'ui.overview.findings.unaudited': 'No contract audited yet',
  'ui.overview.examples.one': '1 example to review', 'ui.overview.examples.many': '{0} examples to review',
  'ui.overview.examples.none': 'No example to review', 'ui.overview.examples.unread': 'The examples could not be read',
  'ui.overview.examples.ai': '{0}% by AI', 'ui.overview.waiting.nothing': 'Nothing to handle and no example to review',
  'ui.overview.contracts.one': '1 contract to decide', 'ui.overview.contracts.many': '{0} contracts to decide',
  'ui.overview.evolutions.one': '1 change to read', 'ui.overview.evolutions.many': '{0} changes to read',
  'ui.overview.waiting.reading': 'Reading what is waiting'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
const read = (examples: OpenProposals | null, contracts: number | null = 0, evolutions: number | null = 0) => ({ examples, contracts, evolutions });
const clean: WaitingFindings = { reading: 'complete', audited: true, total: 0, levels: '', types: [] };
const found: WaitingFindings = { ...clean, total: 13, levels: '7 errors · 6 warnings', types: [{ type: 'agents', name: 'Agents', count: 13 }] };

describe('what waits for the team', () => {
  it('is its findings first, with the examples to review beside them', () => {
    expect(waitingOf(label, found, read({ pendingItems: 7, values: 20, aiValues: 3 })))
      .toEqual({ title: '13 findings to handle', action: 'findings', notes: ['7 examples to review · 15% by AI'] });
    expect(waitingOf(label, { ...found, total: 1 }, read({ pendingItems: 1 })))
      .toEqual({ title: '1 finding to handle', action: 'findings', notes: ['1 example to review'] });
    expect(waitingOf(label, found, read({})).notes).toEqual(['No example to review']);
  });

  it('is said in one sentence when there is nothing to do', () => {
    expect(waitingOf(label, clean, read({ pendingItems: 0 })))
      .toEqual({ title: 'Nothing to handle and no example to review', action: null, notes: [] });
  });

  it('is the examples alone without a finding', () => {
    expect(waitingOf(label, clean, read({ pendingItems: 2 }))).toEqual({ title: 'No finding to handle', action: null, notes: ['2 examples to review'] });
  });

  it('counts the proposed contracts still to decide, and leaves their zone to say they could not be read', () => {
    expect(waitingOf(label, clean, read({}, 1))).toEqual({ title: 'No finding to handle', action: null, notes: ['No example to review', '1 contract to decide'] });
    expect(waitingOf(label, found, read({}, 2)).notes).toEqual(['No example to review', '2 contracts to decide']);
    expect(waitingOf(label, clean, read({}, null))).toEqual({ title: 'No finding to handle', action: null, notes: ['No example to review'] });
  });

  it('counts the changes of contracts agents propose, and leaves their zone to say they could not be read (#550)', () => {
    expect(waitingOf(label, clean, read({}, 0, 1))).toEqual({ title: 'No finding to handle', action: null, notes: ['No example to review', '1 change to read'] });
    expect(waitingOf(label, found, read({}, 2, 3)).notes).toEqual(['No example to review', '2 contracts to decide', '3 changes to read']);
    expect(waitingOf(label, clean, read({}, 0, null))).toEqual({ title: 'No finding to handle', action: null, notes: ['No example to review'] });
  });

  it('is never said to be nothing before everything is read', () => {
    const reading = { title: 'Reading what is waiting', action: null, notes: [] };
    expect(waitingOf(label, NO_FINDINGS_READ, read({}))).toEqual(reading);
    expect(waitingOf(label, clean, undefined)).toEqual(reading);
    expect(waitingOf(label, found, undefined)).toEqual({ title: '13 findings to handle', action: 'findings', notes: [] });
  });

  it('says what could not be read, and leads to « Quality », which says why', () => {
    expect(waitingOf(label, { ...clean, reading: 'partial' }, read({})))
      .toEqual({ title: 'The findings could not be read', action: 'quality', notes: ['No example to review'] });
    expect(waitingOf(label, { ...found, reading: 'partial' }, read({})).notes).toEqual(['Some are missing', 'No example to review']);
    expect(waitingOf(label, clean, read(null))).toEqual({ title: 'No finding to handle', action: null, notes: ['The examples could not be read'] });
  });

  it('is a first audit when no contract was audited', () => {
    expect(waitingOf(label, { ...clean, audited: false }, read({})))
      .toEqual({ title: 'No contract audited yet', action: 'audit', notes: ['No example to review'] });
  });
});
