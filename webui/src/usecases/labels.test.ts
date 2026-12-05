import { describe, expect, it } from 'vitest';
import { labelOf } from './labels';

describe('labelOf', () => {
  it('writes the parameters in place of {0}, {1}', () => {
    expect(labelOf({ k: '{1} of {0}' }, 'k', 'a', 'b')).toBe('b of a');
  });

  it('gives the key of a label it does not know', () => {
    expect(labelOf({}, 'ui.unknown')).toBe('ui.unknown');
  });

  it('writes nothing for a missing parameter', () => {
    expect(labelOf({ k: 'x{0}y' }, 'k')).toBe('xy');
  });
});
