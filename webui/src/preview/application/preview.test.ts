import { describe, expect, it } from 'vitest';
import type { DeliveryCheck, DeliveryFinding } from '../../shared/kernel/foundry';
import { labelOf } from '../../shared/kernel/labels';
import { checkLines, checkName, descriptionEdited, failedCheckNames, fileStatus, findingText, noAi, operationCount, proposers } from './preview';

const label = (key: string, ...parameters: unknown[]) => labelOf({}, key, ...parameters);

const finding = (overrides: Partial<DeliveryFinding> = {}): DeliveryFinding => ({ reason: 'secret', message: 'sent', fails: true, ...overrides });
const check = (overrides: Partial<DeliveryCheck> = {}): DeliveryCheck => ({ check: 'no-secret', name: 'No secret', outcome: 'passed', findings: [], ...overrides });

describe('the checks before delivery', () => {
  it('keep what fails a check apart from what only flags it', () => {
    const [line] = checkLines(label, {}, [check({
      outcome: 'failed', findings: [
        finding({ message: 'a.yaml: secret found (token)', fails: true }),
        finding({ message: 'a.yaml: looks like a credential (iban)', fails: false })
      ]
    })]);
    expect(line?.failing).toEqual(['a.yaml: secret found (token)']);
    expect(line?.flagging).toEqual(['a.yaml: looks like a credential (iban)']);
  });

  it('write a check and a finding again in the language the person has now, when the page knows their code', () => {
    const labels = { 'ui.preview.check.no-secret': 'Aucun secret', 'ui.preview.finding.secret': '{0} : secret ({1})' };
    const french = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
    expect(checkName(french, labels, check())).toBe('Aucun secret');
    expect(findingText(french, labels, finding({ path: 'a.yaml', detail: 'token' }))).toBe('a.yaml : secret (token)');
  });

  it('keep what Foundry sent for a code the page does not know', () => {
    expect(checkName(label, {}, check({ check: 'new-check', name: 'A new check' }))).toBe('A new check');
    expect(findingText(label, {}, finding({ reason: 'new-reason', message: 'a.yaml: new finding' }))).toBe('a.yaml: new finding');
  });
});

describe('the files and checks of the preview', () => {
  it('tells an added file from a modified one', () => {
    expect(fileStatus({ path: 'a.examples.yaml', removedLines: 0, diff: [{ kind: 'added' }] })).toBe('added');
    expect(fileStatus({ path: 'a.examples.yaml', removedLines: 0, diff: [{ kind: 'unchanged' }, { kind: 'added' }] })).toBe('modified');
    expect(fileStatus({ path: 'a.examples.yaml', removedLines: 2, diff: [{ kind: 'removed' }] })).toBe('modified');
  });

  it('never calls the file of dispatchers added: it replaces the one the repository may hold, which Foundry does not read', () => {
    expect(fileStatus({ path: 'examples/refund.metadata.yaml', removedLines: 0, diff: [{ kind: 'added' }] })).toBe('replaced');
  });

  it('counts each operation of the changes once', () => {
    expect(operationCount([{ operation: 'GET /a' }, { operation: 'GET /a' }, { operation: 'POST /a' }])).toBe(2);
  });

  it('says no AI only when the AI-file check flagged nothing', () => {
    expect(noAi([{ check: 'ai-file-flagged', findings: [] }])).toBe(true);
    expect(noAi([{ check: 'ai-file-flagged', findings: [finding({ message: 'x' })] }])).toBe(false);
    expect(noAi([])).toBe(false);
  });

  it('cites each algorithm once, a change without one by its technique', () => {
    const labels = { 'ui.technique.nominal': 'Nominal' };
    expect(proposers(labels, [
      { algorithm: 'schema.example v1', reason: 'nominal' },
      { algorithm: 'schema.example v1', reason: 'nominal' },
      { algorithm: null, reason: 'nominal' }
    ])).toEqual(['schema.example v1', 'Nominal']);
    expect(proposers(labels, [])).toEqual([]);
  });
});

describe('the opening of the pull request (zone 1)', () => {
  it('names the checks that fail, never one that only flags', () => {
    expect(failedCheckNames(label, {}, [
      check({ check: 'openapi-valid', name: 'OpenAPI still valid', outcome: 'passed' }),
      check({ check: 'operation-keys', name: 'Operation keys match the contract', outcome: 'failed' }),
      check({ check: 'ai-file-flagged', name: 'AI-generated files flagged for review', outcome: 'flagged' })
    ])).toEqual(['Operation keys match the contract']);
  });
});

describe('the reviewed text sent with the pull request (zone 4)', () => {
  const saved = { title: 'foundry: examples', body: 'Reviewed.' };

  it('tells an edit not saved yet', () => {
    expect(descriptionEdited(saved, { title: 'foundry: examples', body: 'Reviewed by Lina.' })).toBe(true);
    expect(descriptionEdited(saved, { title: 'foundry: new title', body: 'Reviewed.' })).toBe(true);
  });

  it('sends nothing more when the screen shows what was saved', () => {
    expect(descriptionEdited(saved, { title: 'foundry: examples', body: 'Reviewed.' })).toBe(false);
  });
});
