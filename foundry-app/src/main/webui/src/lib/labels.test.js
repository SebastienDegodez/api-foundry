import { describe, expect, it } from 'vitest';
import { citation, labelOf, techniqueLabel } from './labels.js';

const labels = {
  'ui.technique.boundary-values': 'Boundary values',
  'ui.decision.accepted.by': 'Accepted by {0} · {1}'
};

describe('the labels of the page', () => {
  it('fill their parameters in order', () => {
    expect(labelOf(labels, 'ui.decision.accepted.by', 'Claire', '10:42')).toBe('Accepted by Claire · 10:42');
  });

  it('show the key of a label the message file does not hold', () => {
    expect(labelOf(labels, 'ui.unknown')).toBe('ui.unknown');
  });

  it('name a technique by its label, never by its code', () => {
    expect(techniqueLabel(labels, 'boundary-values')).toBe('Boundary values');
  });

  it('cite the technique then its versioned algorithm', () => {
    expect(citation(labels, { technique: 'boundary-values', algorithm: 'boundary.values v1' }))
      .toBe('Boundary values, boundary.values v1');
    expect(citation(labels, { technique: 'boundary-values', algorithm: null })).toBe('Boundary values');
  });
});
