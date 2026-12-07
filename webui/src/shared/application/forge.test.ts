import { describe, expect, it } from 'vitest';
import { forgeName } from './forge';

describe('forgeName', () => {
  it('names the forge on the opening button', () => {
    expect(forgeName('github')).toBe('GitHub');
    expect(forgeName('azure-devops')).toBe('Azure DevOps');
    expect(forgeName('gitlab')).toBe('gitlab');
  });
});
