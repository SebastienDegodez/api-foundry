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

const sides = (moves: ScoreMove[]) => moveLines(label, moves).map(line => line.sides);

describe('moveLines', () => {
  it('writes when and why, then the share of the points and the total of each audience it moved', () => {
    const [line] = moveLines(label, [move({})]);
    expect(line?.title).toMatch(/^moves\.when\|2026-12-28\|\d\d:\d\d · moves\.cause\.contract · moves\.version\|1\.1$/);
    expect(line?.sides).toEqual([{ audience: 'agents', short: 'moves.short|51|60',
      total: 'moves.short.standing|moves.standing|62|120|status|status.basic|51|moves.standing|72|120|status|status.almost-ready|60', criteria: [] }]);
  });

  it('names the agent card when it is the cause', () => {
    expect(moveLines(label, [move({ cause: 'agent-card' })])[0]?.title).toContain('moves.cause.agent-card');
  });

  it('tells both audiences of a move that left their totals alone when its criteria are not told, else the one whose criteria moved', () => {
    const still = { from: basic, to: basic, criteria: null };
    expect(sides([move({ agents: still, humans: still })])[0]?.map(side => [side.audience, side.short, side.total]))
      .toEqual([['agents', 'moves.same', 'moves.same'], ['humans', 'moves.same', 'moves.same']]);
    const told = move({ agents: { ...still, criteria: [{ criterion: 'call-limit', from: { earned: 5, possible: 5 }, to: { earned: 0, possible: 5 } }] }, humans: { ...still, criteria: [] } });
    expect(sides([told])[0]?.map(side => side.audience)).toEqual(['agents']);
  });

  it('keeps the two moves of one pass apart, whatever comes after them', () => {
    const one = [move({ cause: 'grid' }), move({ cause: 'grid' })];
    const keys = moveLines(label, one).map(line => line.key);
    expect(new Set(keys).size).toBe(2);
    expect(moveLines(label, [move({ at: '2027-01-27T12:00:00Z' }), ...one]).slice(1).map(line => line.key)).toEqual(keys);
  });

  it('writes in short the status when it alone moved, the points when neither the share nor the status did', () => {
    const short = (to: ScoreStanding) => sides([move({ humans: { from: basic, to, criteria: null } })])[0]?.[1]?.short;
    expect(short({ ...basic, status: 'not-ready' })).toBe('moves.short.standing|status.basic|status.not-ready');
    expect(short({ ...basic, earned: 61 })).toBe('moves.short.standing|points|62|120|points|61|120');
    expect(short({ ...basic, possible: 121 })).toBe('moves.short.standing|points|62|120|points|62|121');
  });

  it('writes the change of each criterion of the audience, one more or no more counted told apart from points', () => {
    const [line] = moveLines(label, [move({ cause: 'grid', humans: { from: basic, to: basic, criteria: [
      { criterion: 'conforming-examples', from: { earned: 20, possible: 20 }, to: { earned: 5, possible: 20 } },
      { criterion: 'described-fields', from: { earned: 0, possible: 15 }, to: { earned: 10, possible: 15 } },
      { criterion: 'call-limit', from: { earned: 5, possible: 5 }, to: { earned: 0, possible: 0 } },
      { criterion: 'presentation', from: { earned: 2, possible: 5 }, to: { earned: 8, possible: 10 } },
      { criterion: 'announced-end', from: { earned: 0, possible: 0 }, to: { earned: 0, possible: 5 } }] }
    })]);
    expect(line?.title).toContain('moves.cause.grid');
    expect(line?.sides[1]?.criteria).toEqual([
      'moves.criterion|criterion.conforming-examples|−15',
      'moves.criterion|criterion.described-fields|+10',
      'moves.criterion|criterion.call-limit|moves.uncounted',
      'moves.criterion|criterion.presentation|moves.points|2|5|8|10',
      'moves.criterion|criterion.announced-end|moves.counted|0|5'
    ]);
  });
});
