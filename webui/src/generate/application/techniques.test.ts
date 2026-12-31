import { describe, expect, it } from 'vitest';
import type { Label } from '../../shared/kernel/labels';
import { EVENT_TECHNIQUES, asked, stopped, techniqueRows, toggled } from './techniques';

const label: Label = key => key;
const row = (algorithm: string, state: 'ON' | 'OFF' | 'ALWAYS_ON') => ({ algorithm, version: 1, state });

describe('the techniques of the messages of an events API', () => {
  it('are those that work on the content of a message, the nominal and the boundaries asked for at first', () => {
    expect(EVENT_TECHNIQUES.map(technique => technique.code)).toEqual(['nominal', 'boundary-values', 'equivalence-partitions']);
    expect(asked(EVENT_TECHNIQUES, [])).toEqual(['nominal', 'boundary-values']);
    expect(asked(toggled(EVENT_TECHNIQUES, 'equivalence-partitions'), [])).toEqual(['nominal', 'boundary-values', 'equivalence-partitions']);
    expect(asked(toggled(EVENT_TECHNIQUES, 'nominal'), [])).toEqual(['boundary-values']);
  });

  it('are neither sent nor checked once the team stopped them, and say so', () => {
    const off = stopped([row('boundary.values', 'OFF'), row('equivalence.partitions', 'ON'), row('company.rule', 'OFF')]);
    expect(off).toEqual(['boundary-values']);
    expect(asked(EVENT_TECHNIQUES, off)).toEqual(['nominal']);
    expect(techniqueRows(label, EVENT_TECHNIQUES, off)).toEqual([
      { code: 'nominal', label: 'ui.technique.nominal', checked: true, off: null },
      { code: 'boundary-values', label: 'ui.technique.boundary-values', checked: false, off: 'ui.generate.techniques.off' },
      { code: 'equivalence-partitions', label: 'ui.technique.equivalence-partitions', checked: false, off: null }
    ]);
    expect(stopped([row('equivalence.partitions', 'OFF')])).toEqual(['equivalence-partitions']);
  });
});
