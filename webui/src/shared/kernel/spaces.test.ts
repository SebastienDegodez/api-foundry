import { describe, expect, it } from 'vitest';
import { spaceChoices } from './spaces';

describe('spaceChoices', () => {
  it('writes the name of a team space with its identifier, the identifier alone without a name', () => {
    expect(spaceChoices({ spaces: ['checkout', 'constructor', 'paiements'], names: [{ space: 'paiements', name: 'Paiements {1} $&' }] })).toEqual([
      { id: 'checkout', text: 'checkout' }, { id: 'constructor', text: 'constructor' }, { id: 'paiements', text: 'Paiements {1} $& · paiements' }
    ]);
  });
});
