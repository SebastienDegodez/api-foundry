import { describe, expect, it } from 'vitest';
import { labelOf } from './labels.js';
import { checkLines, descriptionEdited, failedCheckNames, fileStatus, noAi, operationCount } from './preview.js';

const label = (key, ...parameters) => labelOf({}, key, ...parameters);

describe('the checks before delivery', () => {
  it('keep what fails a check apart from what only flags it', () => {
    const [check] = checkLines(label, {}, [{
      name: 'No secret', outcome: 'failed', findings: [
        { message: 'a.yaml: secret found (token)', fails: true },
        { message: 'a.yaml: looks like a credential (iban)', fails: false }
      ]
    }]);
    expect(check.failing).toEqual(['a.yaml: secret found (token)']);
    expect(check.flagging).toEqual(['a.yaml: looks like a credential (iban)']);
  });
});

describe('the files and checks of the preview', () => {
  it('tells an added file from a modified one', () => {
    expect(fileStatus({ removedLines: 0, diff: [{ kind: 'added' }] })).toBe('added');
    expect(fileStatus({ removedLines: 0, diff: [{ kind: 'unchanged' }, { kind: 'added' }] })).toBe('modified');
    expect(fileStatus({ removedLines: 2, diff: [{ kind: 'removed' }] })).toBe('modified');
  });

  it('counts each operation of the changes once', () => {
    expect(operationCount([{ operation: 'GET /a' }, { operation: 'GET /a' }, { operation: 'POST /a' }])).toBe(2);
  });

  it('says no AI only when the AI-file check flagged nothing', () => {
    expect(noAi([{ check: 'ai-file-flagged', findings: [] }])).toBe(true);
    expect(noAi([{ check: 'ai-file-flagged', findings: [{ message: 'x' }] }])).toBe(false);
    expect(noAi([])).toBe(false);
  });
});

describe('the opening of the pull request (zone 1)', () => {
  it('names the checks that fail, never one that only flags', () => {
    expect(failedCheckNames(label, {}, [{ name: 'OpenAPI still valid', outcome: 'passed' },
      { name: 'Operation keys match the contract', outcome: 'failed' },
      { name: 'AI-generated files flagged for review', outcome: 'flagged' }]))
      .toEqual(['Operation keys match the contract']);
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
