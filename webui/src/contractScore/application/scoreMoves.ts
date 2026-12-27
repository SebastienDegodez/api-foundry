// Why the points of a contract moved, as pure functions: Foundry says what moved and its cause, the page only writes it.
import type { AudienceMove, CriterionMove, ScoreMove, ScoreStanding } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { dayAndTime } from '../../shared/kernel/written';
import { AUDIENCES, type Audience } from './contractScore';

// « 2026-12-28 à 10:00 · Contrat modifié · version 1.1 », then what moved for each audience.
export type MoveLine = { key: string; title: string; sides: MoveSide[] };

// What moved for an audience: in short « 51 % → 60 % », then the total with its status, and, for the owner team alone, each
// criterion that moved: « Exemples conformes au contrat : +10 ».
export type MoveSide = { audience: Audience; short: string; total: string; criteria: string[] };

export function moveLines(label: Label, moves: ScoreMove[]): MoveLine[] {
  return moves.map((move, rank) => ({
    // Two moves of one pass share their date: how many come before tells them apart, whatever comes after.
    key: `${move.at} ${moves.slice(rank + 1).filter(older => older.at === move.at).length}`,
    title: [
      label('ui.score.moves.when', ...(dayAndTime(move.at) ?? [])),
      label(`ui.score.moves.cause.${move.cause}`),
      label('ui.score.moves.version', move.version)
    ].join(' · '),
    sides: AUDIENCES.filter(audience => concerns(move, audience)).map(audience => sideOf(label, audience, move[audience]))
  }));
}

const sideOf = (label: Label, audience: Audience, move: AudienceMove): MoveSide => ({
  audience,
  short: shortOf(label, move),
  total: totalOf(label, move),
  criteria: (move.criteria ?? []).map(moved => label('ui.score.moves.criterion', label(`ui.score.criterion.${moved.criterion}`), changeOf(label, moved)))
});

const stays = ({ from, to }: AudienceMove) =>
  from.earned === to.earned && from.possible === to.possible && from.status === to.status;

// An audience nothing moved for is left out. Who does not own the API is not told which criteria moved: a move that left both
// totals alone is shown for both audiences.
function concerns(move: ScoreMove, audience: Audience): boolean {
  const { criteria } = move[audience];
  return !stays(move[audience]) || (criteria ? criteria.length > 0 : AUDIENCES.every(one => stays(move[one])));
}

// What moved, at a glance: the share of the points; the status when it alone moved, the points when neither did. The points of
// the criteria may move and leave the total: two may balance each other, and a bonus adds nothing once the total is full.
function shortOf(label: Label, { from, to }: AudienceMove): string {
  if (from.percent !== to.percent) {
    return label('ui.score.moves.short', from.percent, to.percent);
  }
  if (from.status !== to.status) {
    return label('ui.score.moves.short.standing', label(`ui.score.status.${from.status}`), label(`ui.score.status.${to.status}`));
  }
  const points = ({ earned, possible }: ScoreStanding) => label('ui.score.points', earned, possible);
  return stays({ from, to, criteria: null }) ? label('ui.score.moves.same') : label('ui.score.moves.short.standing', points(from), points(to));
}

function totalOf(label: Label, move: AudienceMove): string {
  const standing = ({ earned, possible, percent, status }: ScoreStanding) =>
    label('ui.score.moves.standing', earned, possible, label('ui.score.status', label(`ui.score.status.${status}`), percent));
  return stays(move) ? label('ui.score.moves.same') : label('ui.score.moves.short.standing', standing(move.from), standing(move.to));
}

// « +10 », « −5 »; « 2 / 5 → 8 / 10 » when what the criterion is worth changed too; « compté, 5 / 10 » once the contract gives something to judge, « plus compté » once it does not any more.
export function changeOf(label: Label, { from, to }: Pick<CriterionMove, 'from' | 'to'>): string {
  if (from.possible !== to.possible) {
    if (to.possible === 0) {
      return label('ui.score.moves.uncounted');
    }
    return from.possible === 0 ? label('ui.score.moves.counted', to.earned, to.possible)
      : label('ui.score.moves.points', from.earned, from.possible, to.earned, to.possible);
  }
  const change = to.earned - from.earned;
  return change > 0 ? `+${change}` : `−${-change}`;
}
