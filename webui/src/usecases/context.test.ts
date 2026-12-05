// Ported from foundry-app/src/main/webui/src/lib/context.test.js by scripts/migration/svelte2react.mjs, in part: only the
// case of what the Review screen uses.
import { describe, expect, it } from 'vitest';
import { forgeName } from './context';

describe('the Context module', () => {
  it('names the forge on the opening button', () => {
    expect(forgeName('github')).toBe('GitHub');
    expect(forgeName('azure-devops')).toBe('Azure DevOps');
    expect(forgeName('gitlab')).toBe('gitlab');
  });
});
