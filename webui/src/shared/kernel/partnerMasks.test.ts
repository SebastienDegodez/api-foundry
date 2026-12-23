import { describe, expect, it } from 'vitest';
import { maskText } from './partnerMasks';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');
const refunds = { operation: 'POST /refunds', name: 'refunds.create', field: null, example: null };

describe('maskText', () => {
  it('names the operation, the field at its place, or the example a mask hides', () => {
    expect(maskText(label, refunds)).toBe('refunds.create');
    expect(maskText(label, { ...refunds, field: { place: 'body', status: null, path: 'note' } })).toBe('ui.partners.mask.request|note|refunds.create');
    expect(maskText(label, { ...refunds, field: { place: 'response', status: '201', path: 'score' } })).toBe('ui.partners.mask.response|score|refunds.create|201');
    expect(maskText(label, { ...refunds, example: 'nominal' })).toBe('ui.partners.mask.example|nominal|refunds.create');
  });
});
