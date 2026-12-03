import { describe, expect, it } from 'vitest';
import { changedField, compatibilityChange, correctedFileName, correctionChecks, correctionPath, correctionPullRequestPath,
  differenceField, differenceSides, fieldDifferences, fixSummary, verdictMark,
  hunkLine, hunks, proposedBy, reason, suggestedVersion } from './correction.js';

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
    expect(proposedBy({ ...preview, compatibility: { algorithm: 'diff.classifier v1' } }))
      .toBe('audit.references v1 · audit.error-responses v1 · diff.classifier v1');
  });

  it('downloads the corrected contract under its own file name', () => {
    expect(correctedFileName('contracts/order-api/openapi.yaml')).toBe('openapi.yaml');
    expect(correctedFileName('Order API-1.3.yaml')).toBe('Order API-1.3.yaml');
  });

  // E1.14: each change classified by diff.classifier v1, as a person reads it
  it('says what each change of compatibility changes, where, and its verdict', () => {
    const paid = { operation: 'GET /orders/{orderId}', part: '200', location: ['body', 'status'], kind: 'enum-value',
      value: 'PAID', sign: 'removed', verdict: 'breaking' };
    expect(compatibilityChange(label, paid)).toEqual({
      text: 'ui.compatibility.change.enum-value.removed(PAID,status,200)',
      where: 'GET /orders/{orderId} · ui.compatibility.response(200)',
      verdict: 'breaking',
      label: 'ui.compatibility.verdict.breaking',
    });
    const response = { operation: 'POST /orders', part: '400', location: [], kind: 'response', value: '',
      sign: 'added', verdict: 'risky' };
    expect(compatibilityChange(label, response).where).toBe('POST /orders');
    const operation = { ...response, part: '', kind: 'operation', sign: 'removed' };
    expect(compatibilityChange(label, operation).where).toBe('POST /orders');
    const email = { ...paid, part: 'request', location: ['body', 'customer', 'email'], kind: 'required' };
    expect(compatibilityChange(label, email).where).toBe('GET /orders/{orderId} · ui.compatibility.request');
  });

  it('names the field of a body, a parameter and a header', () => {
    expect(changedField(label, ['body', 'lines', '[]', 'sku'])).toBe('lines[].sku');
    expect(changedField(label, ['body'])).toBe('body');
    expect(changedField(label, ['query', 'limit'])).toBe('ui.compatibility.parameter(limit,query)');
    expect(changedField(label, ['header', 'X-Count'])).toBe('ui.compatibility.header(X-Count)');
    expect(changedField(label, [])).toBe('');
    expect(changedField(label, ['body', 'payment', '[oneOf]', 'Paypal', 'email'])).toBe('payment(Paypal).email');
    expect(changedField(label, ['body', '[anyOf]', '#1'])).toBe('(#1)');
  });

  it('names an alternative by the field that offers it', () => {
    const paypal = { operation: 'POST /orders', part: 'request', location: ['body', 'payment', '[oneOf]', 'Paypal'],
      kind: 'alternative', value: 'Paypal', sign: 'added', verdict: 'compatible' };
    expect(compatibilityChange(label, paypal).text)
      .toBe('ui.compatibility.change.alternative.added(Paypal,payment,request)');
  });

  it('suggests the next version, or says the current one is not numbered', () => {
    expect(suggestedVersion(label, { currentVersion: '1.3.0', suggestedVersion: '2.0.0' }))
      .toBe('ui.compatibility.version(1.3.0,2.0.0)');
    expect(suggestedVersion(label, { currentVersion: 'v1', suggestedVersion: '' }))
      .toBe('ui.compatibility.noVersion(v1)');
    expect(suggestedVersion(label, { compatibility: 'unavailable', currentVersion: '', suggestedVersion: '' }))
      .toBe('ui.compatibility.unavailable');
  });
});

describe('the field-level differences of a proposed contract', () => {
  const change = (operation, part, location, kind, sign, verdict, value = '') =>
    ({ operation, part, location, kind, value, sign, verdict });
  const email = change('POST /orders', 'request', ['body', 'customer', 'email'], 'required', 'added', 'breaking');
  const shipped = change('GET /orders/{orderId}', '200', ['body', 'status'], 'enum-value', 'added', 'risky', 'SHIPPED');
  const paid = change('GET /orders/{orderId}', '200', ['body', 'status'], 'enum-value', 'removed', 'breaking', 'PAID');
  const header = change('POST /orders', '201', ['header', 'x-request-id'], 'property', 'added', 'compatible');

  it('names the field by its part: the request or the response status', () => {
    expect(differenceField(label, email)).toBe('ui.compatibility.request · customer.email');
    expect(differenceField(label, shipped)).toBe('200 · status');
    expect(differenceField(label, header)).toBe('201 · ui.compatibility.header(x-request-id)');
    expect(differenceField(label, change('POST /orders', '', [], 'operation', 'added', 'compatible')))
      .toBe('ui.differences.operation');
    expect(differenceField(label, change('POST /orders', '404', [], 'response', 'added', 'risky')))
      .toBe('ui.compatibility.response(404)');
    expect(differenceField(label, change('POST /pay', 'request', ['body', 'payment', '[oneOf]', 'Paypal'],
      'alternative', 'added', 'compatible', 'Paypal'))).toBe('ui.compatibility.request · payment');
  });

  it('writes the fact on the side that holds it, and what holds instead on the other', () => {
    expect(differenceSides(label, email)).toEqual({ contract: 'ui.differences.absent.required()',
      proposed: 'ui.differences.fact.required()' });
    expect(differenceSides(label, paid)).toEqual({ contract: 'ui.differences.fact.enum-value(PAID)',
      proposed: 'ui.differences.absent.enum-value(PAID)' });
  });

  it('groups the rows by operation, each with its worst verdict', () => {
    const blocks = fieldDifferences(label, { changes: [paid, email, shipped, header] });

    expect(blocks.map(block => [block.operation, block.verdict, block.rows.length])).toEqual([
      ['GET /orders/{orderId}', 'breaking', 2], ['POST /orders', 'breaking', 2]]);
    expect(blocks[0].label).toBe('ui.compatibility.verdict.breaking');
    expect(blocks[1].rows[1]).toEqual({ field: '201 · ui.compatibility.header(x-request-id)',
      contract: 'ui.differences.absent.property()', proposed: 'ui.differences.fact.property()',
      verdict: 'compatible', label: 'ui.compatibility.verdict.compatible' });
    expect(fieldDifferences(label, { changes: [shipped, header] }).map(block => block.verdict))
      .toEqual(['risky', 'compatible']);
    expect(fieldDifferences(label, { changes: [] })).toEqual([]);
    expect(fieldDifferences(label, null)).toEqual([]);
  });

  it('marks a verdict as the Audit screen marks a level', () => {
    expect(['breaking', 'risky', 'compatible'].map(verdictMark)).toEqual(['✕', '!', '✓']);
  });
});

describe('the checks before opening the pull request of a correction', () => {
  it('names each check and its result, with what a check found', () => {
    const checks = { deliverable: false, checks: [
      { check: 'openapi-valid', outcome: 'passed', findings: [] },
      { check: 'operation-keys', outcome: 'passed', findings: [] },
      { check: 'api-examples-v1alpha1', outcome: 'failed', findings: [{ reason: 'UnrecognisedFile', path: 'x.yaml',
        detail: '' }] },
      { check: 'no-secret', outcome: 'failed', findings: [{ reason: 'SecretFound', path: 'pull-request/body',
        detail: 'GitHub token' }] },
      { check: 'ai-file-flagged', outcome: 'flagged', findings: [] }] };

    expect(correctionChecks(label, checks)).toEqual([
      { check: 'openapi-valid', name: 'ui.correction.check.openapi-valid', outcome: 'passed',
        result: 'ui.preview.outcome.passed', mark: '✓', findings: [] },
      { check: 'operation-keys', name: 'ui.correction.check.operation-keys', outcome: 'not-applicable',
        result: 'ui.correction.check.notApplicable', mark: '–', findings: [] },
      { check: 'api-examples-v1alpha1', name: 'ui.correction.check.api-examples-v1alpha1', outcome: 'failed',
        result: 'ui.preview.outcome.failed', mark: '✕', findings: ['x.yaml'] },
      { check: 'no-secret', name: 'ui.correction.check.no-secret', outcome: 'failed',
        result: 'ui.preview.outcome.failed', mark: '✕', findings: ['pull-request/body · GitHub token'] },
      { check: 'ai-file-flagged', name: 'ui.correction.check.ai-file-flagged', outcome: 'flagged',
        result: 'ui.preview.outcome.flagged', mark: '!', findings: [] }]);
    expect(correctionChecks(label, undefined)).toEqual([]);
  });
});
