// Why the points of a contract moved, as pure functions: Foundry says what moved and its cause, the page only writes it.
import type { AudienceMove, CriterionMove, ScoreMove, ScoreStanding } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { dayAndTime } from '../../shared/kernel/written';

// « 2026-12-28 à 10:00 · Contrat modifié · version 1.1 », in short « Agents 51 % → 60 % », then the total and the status of each audience that moved, and, for the
// owner team alone, each criterion that moved: « Exemples conformes au contrat : agents +10 · humains +20 ».
export type MoveLine = { key: string; title: string; short: string; totals: string[]; criteria: string[] };

export function moveLines(label: Label, moves: ScoreMove[]): MoveLine[] {
  return moves.map((move, rank) => ({
    // Two moves of one pass share their date: how many come before tells them apart, whatever comes after.
    key: `${move.at} ${moves.slice(rank + 1).filter(older => older.at === move.at).length}`,
    title: [
      label('ui.score.moves.when', ...(dayAndTime(move.at) ?? [])),
      label(`ui.score.moves.cause.${move.cause}`),
      label('ui.score.moves.version', move.version)
    ].join(' · '),
    short: shortOf(label, move),
    totals: totalsOf(label, move),
    criteria: criteriaOf(label, move)
  }));
}

// What moved, at a glance: the share of the points each audience had and has; its status when it alone moved, its points when
// neither did.
function shortOf(label: Label, { agents, humans }: ScoreMove): string {
  const audience = (key: 'agents' | 'humans', { from, to }: AudienceMove) => {
    const name = label(`ui.score.criterion.${key}`);
    if (from.percent !== to.percent) {
      return [label('ui.score.moves.short', name, from.percent, to.percent)];
    }
    if (from.status !== to.status) {
      return [label('ui.score.moves.short.standing', name, label(`ui.score.status.${from.status}`), label(`ui.score.status.${to.status}`))];
    }
    const points = ({ earned, possible }: ScoreStanding) => label('ui.score.points', earned, possible);
    return points(from) === points(to) ? [] : [label('ui.score.moves.short.standing', name, points(from), points(to))];
  };
  return [...audience('agents', agents), ...audience('humans', humans)].join(' · ') || label('ui.score.moves.same');
}

// The points of the criteria may move and leave the totals: two may balance each other, and a bonus adds nothing once the
// total is full.
function totalsOf(label: Label, { agents, humans }: ScoreMove): string[] {
  const standing = ({ earned, possible, percent, status }: ScoreStanding) =>
    label('ui.score.moves.standing', earned, possible, label('ui.score.status', label(`ui.score.status.${status}`), percent));
  const line = (key: 'agents' | 'humans', { from, to }: AudienceMove) =>
    standing(from) === standing(to) ? [] : [label(`ui.score.moves.${key}`, standing(from), standing(to))];
  const moved = [...line('agents', agents), ...line('humans', humans)];
  return moved.length > 0 ? moved : [label('ui.score.moves.same')];
}

function criteriaOf(label: Label, { agents, humans }: ScoreMove): string[] {
  const forAgents = agents.criteria ?? [];
  const forHumans = humans.criteria ?? [];
  const written = (key: 'agents' | 'humans', criterion: string, moves: CriterionMove[]) =>
    moves.filter(move => move.criterion === criterion).map(move => label(`ui.score.moves.criterion.${key}`, changeOf(label, move)));
  return [...new Set([...forAgents, ...forHumans].map(move => move.criterion))].map(criterion =>
    label('ui.score.moves.criterion', label(`ui.score.criterion.${criterion}`),
      [...written('agents', criterion, forAgents), ...written('humans', criterion, forHumans)].join(' · ')));
}

// « +10 », « −5 »; « 2 / 5 → 8 / 10 » when what the criterion is worth changed too; « compté, 5 / 10 » once the contract gives something to judge, « plus compté » once it does not any more.
function changeOf(label: Label, { from, to }: CriterionMove): string {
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
