// The ViewModel of the points of a contract, first in the tab « Qualité » of the page of its API: its points for the agents
// and for the humans, the version scored and when, why they moved, and, for its owner team only, where to start to earn
// points, then the detail of each family and of each criterion. Nothing is shown until Foundry answers, nor for an API without points, nor when the reading fails: the rest of the tab stays shown.
// An answer is dropped once the screen shows another API or is closed.
import { useCallback, useEffect, useState } from 'react';
import type { AudienceScore, ContractScore, CriterionFamily, ReadinessStatus, ScoreGrace, ScoreImprovement } from '../../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import { criterionFamilies, readContractScore, type CriterionLine, type CriterionState, type FamilyLines, type Points } from '../../application/contractScore';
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

// Where to start: « Ajouter 8 exemples conformes », « Agents +10 · Humains +20 », and what opens its criterion in the detail.
export type StartLine = { criterion: string; text: string; gain: string; show: () => void };

// Points for one audience: « Agents », « 26 / 55 », and their bar, full or not, none for a bonus, which adds to the total.
export type PointsLine = { key: 'agents' | 'humans'; audience: string; points: string; bar: { width: string; full: boolean } | null };

// A criterion: whether it is earned, its points, why it counts, and, when some are missing, what to do, the points it brings,
// where (« et 3 de plus ») and the screen that helps.
export type CriterionDetail = {
  criterion: string;
  name: string;
  state: CriterionState;
  stateText: string;
  // « Agents 0 / 15 », « Humains 0 / 15 ».
  points: string[];
  why: string;
  toDo: {
    text: string;
    gain: string;
    places: string[];
    more: string | null;
    help: { note: string | null; text: string; open: () => void } | null;
  } | null;
  // Why nothing is to do although points are missing: the bonuses fill the total.
  madeUp: string | null;
  open: boolean;
  toggle: (open: boolean) => void;
};

export type FamilyDetail = {
  family: string;
  name: string;
  points: PointsLine[];
  criteria: CriterionDetail[];
  open: boolean;
  toggle: (open: boolean) => void;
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
    // Where to start to earn points, what brings the most first; none for who only reads the totals, nor without a point left.
    start: StartLine[];
    // Why the points moved, the most recent first; none while they never did. The first ones are shown, the
    // others under « Voir les 2 autres changements ».
    moves: { first: MoveLine[]; others: { text: string; lines: MoveLine[] } | null } | null;
    // The families of criteria (« Comprendre »); empty for who only reads the totals.
    families: FamilyDetail[];
  } | null;
};

// How many improvements, and how many moves, are shown at first: enough to start.
const SHOWN = 3;

export function useContractScoreViewModel({ api, name, labels, onGenerate, onAudit }: ContractScoreViewModelInput): ContractScoreViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [read, setRead] = useState<ContractScore | null>(null);
  // What the person opened or closed, by family and by criterion; a family with something to do, bonuses aside, starts open.
  const [opened, setOpened] = useState<Record<string, boolean>>({});
  const toggle = useCallback((key: string) => (open: boolean) => setOpened(current => ({ ...current, [key]: open })), []);

  useEffect(() => {
    let open = true;
    setRead(null);
    setOpened({});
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
  const helpOn = (criterion: string, version: string): NonNullable<CriterionDetail['toDo']>['help'] => {
    if (criterion === 'conforming-examples' && onGenerate) {
      return { note: label('ui.score.improve.generate.note'), text: label('ui.score.improve.generate'), open: () => onGenerate({ name, version }) };
    }
    if (criterion === 'declared-errors' && onAudit) {
      return { note: null, text: label('ui.score.improve.audit'), open: () => onAudit({ name, version }) };
    }
    return null;
  };
  const textOf = ({ criterion, count }: ScoreImprovement) => label(`ui.score.improve.${criterion}${count === 1 ? '.one' : '.many'}`, count);
  // « Débloque le statut » when a limit waits for it.
  const gainOf = (limits: string[], { criterion, agents, humans }: ScoreImprovement) => [
    ...(agents > 0 ? [label('ui.score.improve.agents', agents)] : []),
    ...(humans > 0 ? [label('ui.score.improve.humans', humans)] : []),
    ...(limits.includes(criterion) ? [label('ui.score.improve.status')] : [])
  ].join(' · ');
  const movesOf = (lines: MoveLine[]) => {
    const others = lines.slice(SHOWN);
    return lines.length === 0 ? null : {
      first: lines.slice(0, SHOWN),
      others: others.length === 0 ? null : { text: label(`ui.score.moves.others.${others.length === 1 ? 'one' : 'many'}`, others.length), lines: others }
    };
  };
  // « 11 / 15 »; « +2 » for a bonus.
  const written = (family: CriterionFamily, { earned, possible }: Points) =>
    family === 'bonus' ? label('ui.score.bonus', earned) : label('ui.score.points', earned, possible);
  const pointsOf = (family: CriterionFamily, line: { agents: Points | null; humans: Points | null }): PointsLine[] =>
    (['agents', 'humans'] as const).flatMap(key => {
      const points = line[key];
      return points === null ? [] : [{
        key,
        audience: label(`ui.score.criterion.${key}`),
        points: written(family, points),
        bar: family === 'bonus' ? null : { width: `${(100 * points.earned) / points.possible}%`, full: points.earned === points.possible }
      }];
    });
  const criterionOf = (version: string, limits: string[], family: CriterionFamily) => ({ criterion, state, improvement, ...line }: CriterionLine): CriterionDetail => ({
    criterion,
    name: label(`ui.score.criterion.${criterion}`),
    state,
    stateText: label(`ui.score.state.${state}`),
    points: pointsOf(family, line).map(({ audience, points }) => label('ui.score.criterion.points', audience, points)),
    why: label(`ui.score.why.${criterion}`),
    toDo: improvement && {
      text: textOf(improvement),
      gain: gainOf(limits, improvement),
      places: improvement.places,
      more: improvement.places.length > 0 && improvement.count > improvement.places.length
        ? label('ui.score.improve.more', improvement.count - improvement.places.length) : null,
      help: helpOn(criterion, version)
    },
    madeUp: improvement === null && state !== 'earned' ? label('ui.score.detail.madeUp') : null,
    open: opened[criterion] ?? false,
    toggle: toggle(criterion)
  });
  const detailOf = (score: ContractScore) => {
    const limits = [...score.agents.limits, ...score.humans.limits];
    const families: FamilyLines[] = criterionFamilies(score);
    const familyOf = (criterion: string) => families.find(({ lines }) => lines.some(line => line.criterion === criterion))?.family;
    return {
      start: (score.improvements ?? []).slice(0, SHOWN).map(improvement => ({
        criterion: improvement.criterion,
        text: textOf(improvement),
        gain: gainOf(limits, improvement),
        show: () => setOpened(current => ({ ...current, [`family ${familyOf(improvement.criterion)}`]: true, [improvement.criterion]: true }))
      })),
      families: families.map(({ family, lines, ...points }): FamilyDetail => ({
        family,
        name: label(`ui.score.family.${family}`),
        points: pointsOf(family, points),
        criteria: lines.map(criterionOf(score.version, limits, family)),
        open: opened[`family ${family}`] ?? lines.some(({ state, improvement }) => state !== 'extra' && improvement !== null),
        toggle: toggle(`family ${family}`)
      }))
    };
  };
  return {
    label,
    score: read && {
      totals: (['agents', 'humans'] as const).map(key => totalOf(key, read[key])),
      scored: label('ui.score.scored', read.version, ...(dayAndTime(read.scoredAt) ?? [])),
      moves: movesOf(moveLines(label, read.moves ?? [])),
      ...detailOf(read)
    }
  };
}
