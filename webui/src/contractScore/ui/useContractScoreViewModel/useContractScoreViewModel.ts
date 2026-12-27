// The ViewModel of the points of a contract, first in the tab « Qualité » of the page of its API: its points for the agents
// and for the humans, the version scored and when, why they moved, and, for its owner team only, how to earn points and those
// of each criterion. Nothing is
// shown until Foundry answers, nor for an API without points, nor when the reading fails: the rest of the tab stays shown.
// An answer is dropped once the screen shows another API or is closed.
import { useCallback, useEffect, useState } from 'react';
import type { AudienceScore, ContractScore, CriterionPoints, ReadinessStatus, ScoreGrace, ScoreImprovement } from '../../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import { criterionFamilies, readContractScore } from '../../application/contractScore';
import { moveLines, type MoveLine } from '../../application/scoreMoves';
import type { ContractScoreGateway } from '../../application/ContractScoreGateway';

export type ContractScoreViewModelInput = {
  api: ContractScoreGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  // Opens the screen that generates the examples of this version, or the audit of its contract; none where that screen is not.
  onGenerate?: ((contract: ScoredContract) => void) | undefined;
  onAudit?: ((contract: ScoredContract) => void) | undefined;
};

// The version of the API the points are those of.
export type ScoredContract = { name: string; version: string };

// What to do to earn points: « Ajouter 8 exemples conformes », « Agents +10 · Humains +20 », « Débloque le statut » when a limit waits for it, where, and the screen that helps.
export type ImprovementLine = {
  criterion: string;
  text: string;
  gain: string;
  where: string | null;
  help: { note: string | null; text: string; open: () => void } | null;
};

export type ContractScoreViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // None until read, and for an API without points.
  score: {
    // « Agents : 62 / 120 », then « Humains : 56 / 105 », each with its status (« Base · 51 % »), the reasons that keep it
    // under the one its points give, and the width of its bar; and, while the status is only kept since the grid changed, until
    // when and what it takes to keep it.
    totals: { key: 'agents' | 'humans'; text: string; status: string; grace: string | null; limits: string[]; width: string }[];
    // « Version 1.0, notée le 2026-12-27 à 10:00 ».
    scored: string;
    // How to earn points, what brings the most first; none for who only reads the totals. The first ones are shown, the others
    // under « Voir les 9 autres ».
    improvements: { first: ImprovementLine[]; others: { text: string; lines: ImprovementLine[] } | null } | null;
    // Why the points moved, the most recent first; none while they never did. The first ones are shown, as above.
    moves: { first: MoveLine[]; others: { text: string; lines: MoveLine[] } | null } | null;
    // The families of criteria (« Comprendre »), each with its lines; empty for who only reads the totals.
    families: { family: string; name: string; criteria: { criterion: string; name: string; agents: string; humans: string }[] }[];
  } | null;
};

// How many improvements, and how many moves, are shown at first: enough to start.
const SHOWN = 3;

export function useContractScoreViewModel({ api, name, labels, onGenerate, onAudit }: ContractScoreViewModelInput): ContractScoreViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [read, setRead] = useState<ContractScore | null>(null);

  useEffect(() => {
    let open = true;
    setRead(null);
    readContractScore(api, name).then(answer => {
      if (open) {
        setRead(answer);
      }
    }, () => undefined);
    return () => {
      open = false;
    };
  }, [api, name]);

  const nameOf = (status: ReadinessStatus) => label(`ui.score.status.${status}`);
  const graceOf = (status: ReadinessStatus, { until, missingPoints }: ScoreGrace) => {
    const some = missingPoints === 1 ? 'one' : 'many';
    return label(`ui.score.grace.${missingPoints === 0 ? 'limits' : some}`, nameOf(status), dayAndTime(until)?.[0], missingPoints);
  };
  const totalOf = (key: 'agents' | 'humans', { earned, possible, percent, status, limits, grace }: AudienceScore) => ({
    key,
    text: label(`ui.score.${key}`, earned, possible),
    status: label('ui.score.status', grace ? label('ui.score.status.toConfirm', nameOf(status)) : nameOf(status), percent),
    grace: grace ? graceOf(status, grace) : null,
    limits: limits.map(reason => label(`ui.score.limit.${reason}`)),
    width: `${percent}%`
  });
  const helpOn = (criterion: string, version: string): ImprovementLine['help'] => {
    if (criterion === 'conforming-examples' && onGenerate) {
      return { note: label('ui.score.improve.generate.note'), text: label('ui.score.improve.generate'), open: () => onGenerate({ name, version }) };
    }
    if (criterion === 'declared-errors' && onAudit) {
      return { note: null, text: label('ui.score.improve.audit'), open: () => onAudit({ name, version }) };
    }
    return null;
  };
  const lineOf = (version: string, limits: string[]) => ({ criterion, agents, humans, count, places }: ScoreImprovement): ImprovementLine => ({
    criterion,
    text: label(`ui.score.improve.${criterion}${count === 1 ? '.one' : '.many'}`, count),
    gain: [
      ...(agents > 0 ? [label('ui.score.improve.agents', agents)] : []),
      ...(humans > 0 ? [label('ui.score.improve.humans', humans)] : []),
      ...(limits.includes(criterion) ? [label('ui.score.improve.status')] : [])
    ].join(' · '),
    where: places.length === 0 ? null
      : [places.join(', '), ...(count > places.length ? [label('ui.score.improve.more', count - places.length)] : [])].join(' '),
    help: helpOn(criterion, version)
  });
  // The first lines, and the others folded under how many they are; none without a line.
  const shownFirst = <Line,>(lines: Line[], key: string) => {
    const others = lines.slice(SHOWN);
    return lines.length === 0 ? null : {
      first: lines.slice(0, SHOWN),
      others: others.length === 0 ? null : { text: label(`${key}.${others.length === 1 ? 'one' : 'many'}`, others.length), lines: others }
    };
  };
  const improvementsOf = ({ version, agents, humans, improvements }: ContractScore) => {
    const lines = (improvements ?? []).map(lineOf(version, [...agents.limits, ...humans.limits]));
    return shownFirst(lines, 'ui.score.improve.others');
  };
  // « 11 / 15 »; « +2 » for a bonus.
  const points = (counted: CriterionPoints | null) => {
    if (!counted) {
      return label('ui.score.notCounted');
    }
    return counted.family === 'bonus' ? label('ui.score.bonus', counted.earned) : label('ui.score.points', counted.earned, counted.possible);
  };
  return {
    label,
    score: read && {
      totals: (['agents', 'humans'] as const).map(key => totalOf(key, read[key])),
      scored: label('ui.score.scored', read.version, ...(dayAndTime(read.scoredAt) ?? [])),
      improvements: improvementsOf(read),
      moves: shownFirst(moveLines(label, read.moves ?? []), 'ui.score.moves.others'),
      families: criterionFamilies(read).map(({ family, lines }) => ({
        family,
        name: label(`ui.score.family.${family}`),
        criteria: lines.map(({ criterion, agents, humans }) =>
          ({ criterion, name: label(`ui.score.criterion.${criterion}`), agents: points(agents), humans: points(humans) }))
      }))
    }
  };
}
