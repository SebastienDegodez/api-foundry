import { describe, expect, it } from 'vitest';
import type { ScoreMove, ScoreStanding } from '../../shared/kernel/foundry';
import { moveLines } from './scoreMoves';

const label = (key: string, ...parameters: unknown[]) => [key.replace('ui.score.', ''), ...parameters].join('|');
const basic: ScoreStanding = { earned: 62, possible: 120, percent: 51, status: 'basic' };
const better: ScoreStanding = { earned: 72, possible: 120, percent: 60, status: 'almost-ready' };
const move = (overrides: Partial<ScoreMove>): ScoreMove => ({
  at: '2026-12-28T12:00:00Z', version: '1.1', cause: 'contract',
  agents: { from: basic, to: better, criteria: null }, humans: { from: basic, to: basic, criteria: null }, ...overrides
});

describe('moveLines', () => {
  it('writes when, why, and the total of the audience that moved alone', () => {
    const [line] = moveLines(label, [move({})]);
    expect(line?.title).toMatch(/^moves\.when\|2026-12-28\|\d\d:\d\d · moves\.cause\.contract · moves\.version\|1\.1$/);
    expect(line?.short).toBe('moves.short|criterion.agents|51|60');
    expect(line?.totals).toEqual(['moves.agents|moves.standing|62|120|status|status.basic|51|moves.standing|72|120|status|status.almost-ready|60']);
    expect(line?.criteria).toEqual([]);
  });

  it('keeps the two moves of one pass apart, whatever comes after them', () => {
    const one = [move({ cause: 'grid' }), move({ cause: 'grid' })];
    const keys = moveLines(label, one).map(line => line.key);
    expect(new Set(keys).size).toBe(2);
    expect(moveLines(label, [move({ at: '2027-01-27T12:00:00Z' }), ...one]).slice(1).map(line => line.key)).toEqual(keys);
  });

  it('writes a fall of the humans, whose status alone moved', () => {
    const [line] = moveLines(label, [move({ agents: { from: basic, to: basic, criteria: null }, humans: { from: basic, to: { ...basic, status: 'not-ready' }, criteria: null } })]);
    expect(line?.short).toBe('moves.short.standing|criterion.humans|status.basic|status.not-ready');
    expect(line?.totals).toEqual(['moves.humans|moves.standing|62|120|status|status.basic|51|moves.standing|62|120|status|status.not-ready|51']);
  });

  it('writes the points in short when neither the share nor the status moved', () => {
    expect(moveLines(label, [move({ agents: { from: basic, to: { ...basic, earned: 61 }, criteria: null } })])[0]?.short)
      .toBe('moves.short.standing|criterion.agents|points|62|120|points|61|120');
  });

  it('writes each criterion once with its change for each audience, one more or no more counted told apart from points', () => {
    const [line] = moveLines(label, [move({
      cause: 'grid',
      agents: { from: basic, to: basic, criteria: [
        { criterion: 'conforming-examples', from: { earned: 0, possible: 10 }, to: { earned: 10, possible: 10 } },
        { criterion: 'call-limit', from: { earned: 5, possible: 5 }, to: { earned: 0, possible: 0 } }] },
      humans: { from: basic, to: basic, criteria: [
        { criterion: 'conforming-examples', from: { earned: 20, possible: 20 }, to: { earned: 5, possible: 20 } },
        { criterion: 'presentation', from: { earned: 2, possible: 5 }, to: { earned: 8, possible: 10 } },
        { criterion: 'announced-end', from: { earned: 0, possible: 0 }, to: { earned: 0, possible: 5 } }] }
    })]);
    expect(line?.title).toContain('moves.cause.grid');
    expect([line?.short, line?.totals]).toEqual(['moves.same', ['moves.same']]);
    expect(line?.criteria).toEqual([
      'moves.criterion|criterion.conforming-examples|moves.criterion.agents|+10 · moves.criterion.humans|−15',
      'moves.criterion|criterion.call-limit|moves.criterion.agents|moves.uncounted',
      'moves.criterion|criterion.presentation|moves.criterion.humans|moves.points|2|5|8|10',
      'moves.criterion|criterion.announced-end|moves.criterion.humans|moves.counted|0|5'
    ]);
  });
});
