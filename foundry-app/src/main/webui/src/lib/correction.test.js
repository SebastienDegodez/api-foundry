import { describe, expect, it } from 'vitest';
import { correctedFileName, correctionPath, correctionPullRequestPath, fixSummary, hunkLine, hunks, proposedBy, reason }
  from './correction.js';

const label = (key, ...values) => `${key}${values.length ? `(${values.join(',')})` : ''}`;
const unchanged = text => ({ kind: 'UNCHANGED', text });

describe('the corrected version of an audited contract', () => {
  it('asks Foundry for the correction of one contract key', () => {
    expect(correctionPath('microcks:Order API-1.3.yaml'))
      .toBe('/api/audits/correction?contract=microcks%3AOrder%20API-1.3.yaml');
    expect(correctionPullRequestPath('git:openapi.yaml', '3bf0'))
      .toBe('/api/audits/correction/pull-request?contract=git%3Aopenapi.yaml&digest=3bf0');
  });

  it('cuts the diff into hunks with three lines of context, as git numbers them', () => {
    const diff = [...Array(10).keys()].map(index => unchanged(`line ${index + 1}`));
    diff.splice(5, 1, { kind: 'REMOVED', text: 'line 6' }, { kind: 'ADDED', text: 'line six' });
    diff.push(...[...Array(10).keys()].map(index => unchanged(`tail ${index + 1}`)));
    diff.push({ kind: 'ADDED', text: 'new' });

    const cut = hunks(diff);

    expect(cut.map(hunk => hunk.header)).toEqual(['@@ -3,7 +3,7 @@', '@@ -18,3 +18,4 @@']);
    expect(cut[0].lines.map(hunkLine)).toEqual(['  line 3', '  line 4', '  line 5', '- line 6', '+ line six',
      '  line 7', '  line 8', '  line 9']);
    expect(cut[1].lines.map(hunkLine)).toEqual(['  tail 8', '  tail 9', '  tail 10', '+ new']);
  });

  it('keeps two close changes in one hunk and gives none for an unchanged text', () => {
    const diff = [unchanged('a'), { kind: 'ADDED', text: 'b' }, unchanged('c'), { kind: 'REMOVED', text: 'd' }];

    expect(hunks(diff).map(hunk => hunk.header)).toEqual(['@@ -1,3 +1,3 @@']);
    expect(hunks([unchanged('a')])).toEqual([]);
    expect(hunks([{ kind: 'ADDED', text: 'first' }, unchanged('a')])[0].header).toBe('@@ -1,1 +1,2 @@');
  });

  it('explains each change with the rule message, its place and what changed', () => {
    const labels = { 'ui.audit.rule.audit.references': 'Unresolved reference {0}' };
    const corrected = { rule: 'audit.references', arguments: ['#/components/schemas/Adress'], site: 'POST /orders',
      line: 24, places: 1, outcome: 'corrected', correction: '#/components/schemas/Address' };
    const left = { rule: 'audit.examples', arguments: [], site: 'POST /orders', line: 10, places: 3,
      outcome: 'rule-not-corrected', correction: '' };

    expect(reason(label, labels, corrected)).toEqual({ message: 'Unresolved reference #/components/schemas/Adress',
      place: 'POST /orders', line: 24, outcome: 'ui.correction.change.audit.references(#/components/schemas/Address)',
      corrected: true });
    expect(reason(label, labels, left)).toEqual({ message: 'audit.examples', place: 'ui.audit.where.operations(3)',
      line: 10, outcome: 'ui.correction.reason.rule-not-corrected', corrected: false });
  });

  it('sums up the correction in zone 4 and names the rules that propose it', () => {
    const preview = { corrected: 2, corrections: [
      { citation: 'audit.references v1', outcome: 'corrected' },
      { citation: 'audit.error-responses v1', outcome: 'corrected' },
      { citation: 'audit.error-responses v1', outcome: 'corrected' },
      { citation: 'audit.examples v1', outcome: 'rule-not-corrected' }] };

    expect(fixSummary(label, preview)).toBe('ui.correction.propose.detail(2,4)');
    expect(fixSummary(label, null)).toBe('ui.correction.propose.pending');
    expect(proposedBy(preview)).toBe('audit.references v1 · audit.error-responses v1');
  });

  it('downloads the corrected contract under its own file name', () => {
    expect(correctedFileName('contracts/order-api/openapi.yaml')).toBe('openapi.yaml');
    expect(correctedFileName('Order API-1.3.yaml')).toBe('Order API-1.3.yaml');
  });
});
