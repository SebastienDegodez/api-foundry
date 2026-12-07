import { describe, expect, it } from 'vitest';
import { citation, labelOf, refusalText, techniqueLabel, textOf } from './labels';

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

describe('refusalText', () => {
  it('writes a refusal again from its reason and parameters in the language of the labels', () => {
    const labels = { 'ui.refusal.unknown-space': 'Espace {0} inconnu' };
    expect(refusalText(labels, { message: 'Unknown space acme', reason: 'unknown-space', parameters: ['acme'] }))
      .toBe('Espace acme inconnu');
  });

  it('keeps the message Foundry wrote for a reason the page does not know, and nothing without a refusal', () => {
    expect(refusalText({}, { message: 'Unknown space acme', reason: 'unknown-space' })).toBe('Unknown space acme');
    expect(refusalText({ 'ui.refusal.': 'x' }, { message: 'Network down' })).toBe('Network down');
    expect(refusalText({}, null)).toBe('');
  });
});

describe('techniqueLabel', () => {
  it('names a technique by its label, never by its code', () => {
    expect(techniqueLabel({ 'ui.technique.boundary-values': 'Boundary values' }, 'boundary-values')).toBe('Boundary values');
  });

  it('shows the code of a technique it does not know', () => {
    expect(techniqueLabel({}, 'mutation')).toBe('mutation');
  });
});

describe('citation', () => {
  it('cites the technique then its versioned algorithm', () => {
    const labels = { 'ui.technique.boundary-values': 'Boundary values' };
    expect(citation(labels, { technique: 'boundary-values', algorithm: 'boundary.values v1' })).toBe('Boundary values, boundary.values v1');
    expect(citation(labels, { technique: 'boundary-values', algorithm: null })).toBe('Boundary values');
  });
});

describe('textOf', () => {
  const labels = { 'ui.preview.check.operation-keys': 'Clés {0}' };
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

  it('writes again in the language of the person what Foundry wrote, when the page has the label', () => {
    expect(textOf(label, labels, 'ui.preview.check.operation-keys', 'Operation keys', 'x')).toBe('Clés x');
  });

  it('keeps the text Foundry sent for a key the page does not know', () => {
    expect(textOf(label, labels, 'ui.preview.check.other', 'Another check')).toBe('Another check');
  });
});
