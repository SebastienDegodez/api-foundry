import { describe, expect, it } from 'vitest';
import { checkLines } from './preview.js';

describe('the checks before delivery', () => {
  it('keep what fails a check apart from what only flags it', () => {
    const [check] = checkLines([{
      name: 'No secret', outcome: 'failed', findings: [
        { message: 'a.yaml: secret found (token)', fails: true },
        { message: 'a.yaml: looks like a credential (iban)', fails: false }
      ]
    }]);
    expect(check.failing).toEqual(['a.yaml: secret found (token)']);
    expect(check.flagging).toEqual(['a.yaml: looks like a credential (iban)']);
  });
});
