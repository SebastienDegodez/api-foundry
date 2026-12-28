import { describe, expect, it } from 'vitest';
import { meaningView } from './meanings';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');

describe('what the contract says of a field', () => {
  it('writes its description, its default value, its example and that it is deprecated', () => {
    expect(meaningView(label, { meaning: { description: 'Devise', default: 'EUR', example: 'USD', deprecated: true } })).toEqual({
      deprecated: 'ui.operations.meaning.deprecated',
      description: 'Devise',
      values: ['ui.operations.meaning.default EUR', 'ui.operations.meaning.example USD']
    });
  });

  it('invents nothing the contract does not say', () => {
    const silent = { deprecated: null, description: null, values: [] };
    expect(meaningView(label, {})).toEqual(silent);
    expect(meaningView(label, { meaning: { deprecated: false } })).toEqual(silent);
  });
});
