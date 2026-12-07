import { describe, expect, it } from 'vitest';
import { sourceText } from './flows';

describe('the sources of each contract', () => {
  it('names a source by its kind and artifact', () => {
    expect(sourceText({ source: 'microcks', artifact: 'Order API-1.3.yaml' })).toBe('Microcks · Order API-1.3.yaml');
    expect(sourceText({ source: 'git', artifact: 'openapi.yaml' })).toBe('git · openapi.yaml');
    expect(sourceText({ source: 'file', artifact: 'x.yaml' })).toBe('file · x.yaml');
  });
});
