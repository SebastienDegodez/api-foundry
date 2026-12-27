// The ViewModel of the points of a contract, first in the tab « Qualité » of the page of its API: its points for the agents and
// for the humans side by side, the version scored and when, why they moved, family by family, and, for its owner team only, what
// to correct first. Nothing is shown until Foundry answers, nor for an API without points, nor when the reading fails: the rest
// of the tab stays shown. An answer is dropped once the screen shows another API or is closed.
import { useCallback, useEffect, useState } from 'react';
import type { ContractScore, ReadinessStatus, ScoreGrace } from '../../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import { AUDIENCES, byAudience, correctionsOf, criterionFamilies, readContractScore, type Audience, type ByAudience, type Correction, type CriterionLine, type Points } from '../../application/contractScore';
import { moveLines, type MoveLine, type MoveSide } from '../../application/scoreMoves';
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

// An audience, « Agents » or « Humains », told by its mark and its colour, never by its colour alone.
export type NamedAudience = { audience: Audience; name: string };

// « 26 / 55 », « +10 » or « +2 » for an audience; and, for a family, the width of its bar, none for the bonuses.
export type AudiencePoints = NamedAudience & { points: string };
export type AudienceBar = AudiencePoints & { width: string | null };

// Where an audience stands: « Base », « 51 % · 62 / 120 » and the width of the bar.
export type AudienceStanding = NamedAudience & { status: string; share: string; width: string };

// A criterion: « Exemples conformes au contrat », « À faire » and its points for each audience the grid counts it for; opened,
// why it counts, then what to do or, when the bonuses already make up for its missing points, that nothing is.
export type CriterionDetail = {
  criterion: string;
  name: string;
  // Whether nothing is left in it, marked by a check.
  earned: boolean;
  stateText: string;
  points: AudiencePoints[];
  why: string;
  correction: CorrectionDetail | null;
  madeUp: string | null;
  open: boolean;
  toggle: (open: boolean) => void;
};

// What to do: « Ajouter 8 exemples conformes », the points that brings to each audience, whether a status waits for it, where
// (« et 3 de plus ») and the screen that helps.
export type CorrectionDetail = {
  text: string;
  gains: AudiencePoints[];
  unlocks: string | null;
  places: string[];
  more: string | null;
  help: { note: string | null; text: string; open: () => void } | null;
};

// A family: « Comprendre » and its points for each audience; and, for the owner team alone, « 3 à corriger » (« Acquis » once
// every point is, « Rien à corriger » when the bonuses make up for some) and, opened, its criteria.
export type FamilyLine = {
  family: string;
  name: string;
  points: AudienceBar[];
  detail: {
    summary: string;
    earned: boolean;
    criteria: CriterionDetail[];
    note: string | null;
    open: boolean;
    toggle: (open: boolean) => void;
  } | null;
};

export type ContractScoreViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // None until read, and for an API without points.
  score: {
    standings: AudienceStanding[];
    // What holds a status, told once with the audiences it holds: until when it is kept since the grid changed, and what it takes
    // to keep it; then the reasons that keep it under the one its points give.
    reasons: { text: string; audiences: NamedAudience[] }[];
    // « Version 1.0, notée le 2026-12-27 à 10:00 ».
    scored: string;
    // The correction that brings the most, whose criterion opens in its family; none for who only reads the totals, nor without a point left.
    first: { criterion: string; text: string; gains: AudiencePoints[]; unlocks: string | null; show: () => void } | null;
    // Why the points moved, the most recent first; none while they never did. The first ones are shown, the others under
    // « Voir les 2 autres changements ».
    moves: { first: NamedMove[]; others: { text: string; lines: NamedMove[] } | null } | null;
    // The families of criteria (« Comprendre »).
    families: FamilyLine[];
    // Whether what to correct stays with the owner team, for who does not read it.
    withheld: boolean;
  } | null;
};

export type NamedMove = Omit<MoveLine, 'sides'> & { sides: (MoveSide & NamedAudience)[] };

type Opened = { family: string | null; criterion: string | null };

const CLOSED: Opened = { family: null, criterion: null };

// How many moves are shown at first.
const SHOWN = 3;

// The places of a criterion the page writes: enough to start, the others are told by their number.
const SHOWN_PLACES = 5;

export function useContractScoreViewModel({ api, name, labels, onGenerate, onAudit }: ContractScoreViewModelInput): ContractScoreViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [read, setRead] = useState<ContractScore | null>(null);
  // One family and one criterion are open at a time, so that the page stays short; none at first.
  const [opened, setOpened] = useState<Opened>(CLOSED);

  useEffect(() => {
    let open = true;
    setRead(null);
    setOpened(CLOSED);
    readContractScore(api, name).then(answer => {
      if (open) {
        setRead(answer);
      }
    }, () => undefined);
    return () => {
      open = false;
    };
  }, [api, name]);

  const named = useCallback((audience: Audience): NamedAudience => ({ audience, name: label(`ui.score.criterion.${audience}`) }), [label]);
  const nameOf = (status: ReadinessStatus) => label(`ui.score.status.${status}`);
  const graceOf = (status: ReadinessStatus, { until, missingPoints }: ScoreGrace) => {
    const some = missingPoints === 1 ? 'one' : 'many';
    return label(`ui.score.grace.${missingPoints === 0 ? 'limits' : some}`, nameOf(status), dayAndTime(until)?.[0], missingPoints);
  };
  const standingOf = (score: ContractScore) => (audience: Audience): AudienceStanding => {
    const { earned, possible, percent, status, grace } = score[audience];
    return {
      ...named(audience),
      status: grace ? label('ui.score.status.toConfirm', nameOf(status)) : nameOf(status),
      share: label('ui.score.share', percent, earned, possible),
      width: `${percent}%`
    };
  };
  const reasonsOf = (score: ContractScore) => {
    const told = byAudience(audience => {
      const { status, grace, limits } = score[audience];
      return [...(grace ? [graceOf(status, grace)] : []), ...limits.map(reason => label(`ui.score.limit.${reason}`))];
    });
    return [...new Set(AUDIENCES.flatMap(audience => told[audience]))]
      .map(text => ({ text, audiences: AUDIENCES.filter(audience => told[audience].includes(text)).map(audience => named(audience)) }));
  };
  const helpOn = (criterion: string, version: string): CorrectionDetail['help'] => {
    if (criterion === 'conforming-examples' && onGenerate) {
      return { note: label('ui.score.improve.generate.note'), text: label('ui.score.improve.generate'), open: () => onGenerate({ name, version }) };
    }
    if (criterion === 'declared-errors' && onAudit) {
      return { note: null, text: label('ui.score.improve.audit'), open: () => onAudit({ name, version }) };
    }
    return null;
  };
  const textOf = ({ criterion, count }: Correction) => label(`ui.score.improve.${criterion}${count === 1 ? '.one' : '.many'}`, count);
  const gainsOf = (correction: Correction): AudiencePoints[] => AUDIENCES.filter(audience => correction[audience] > 0)
    .map(audience => ({ ...named(audience), points: label('ui.score.bonus', correction[audience]) }));
  const unlocksOf = ({ unlocks }: Correction) => (unlocks ? label('ui.score.improve.status') : null);
  const movesOf = (moves: MoveLine[]) => {
    const lines = moves.map(move => ({ ...move, sides: move.sides.map(side => ({ ...side, ...named(side.audience) })) }));
    const others = lines.slice(SHOWN);
    return lines.length === 0 ? null : {
      first: lines.slice(0, SHOWN),
      others: others.length === 0 ? null : { text: label(`ui.score.moves.others.${others.length === 1 ? 'one' : 'many'}`, others.length), lines: others }
    };
  };
  const correctionOf = (version: string, correction: Correction): CorrectionDetail => {
    const { criterion, count } = correction;
    const places = correction.places.slice(0, SHOWN_PLACES);
    return {
      text: textOf(correction),
      gains: gainsOf(correction),
      unlocks: unlocksOf(correction),
      places,
      more: places.length > 0 && count > places.length ? label('ui.score.improve.more', count - places.length) : null,
      help: helpOn(criterion, version)
    };
  };
  // « 26 / 55 »; « +2 » for the bonuses.
  const written = ({ earned, possible }: Points) =>
    possible === 0 ? label('ui.score.bonus', earned) : label('ui.score.points', earned, possible);
  const barsOf = (points: ByAudience<Points | null>): AudienceBar[] => AUDIENCES.flatMap(audience => {
    const own = points[audience];
    return own ? [{ ...named(audience), points: written(own), width: own.possible > 0 ? `${Math.round((100 * own.earned) / own.possible)}%` : null }] : [];
  });
  const criterionOf = (version: string) => ({ criterion, state, points, correction }: CriterionLine): CriterionDetail => ({
    criterion,
    name: label(`ui.score.criterion.${criterion}`),
    earned: state === 'earned',
    stateText: label(`ui.score.state.${state}`),
    points: barsOf(points),
    why: label(`ui.score.why.${criterion}`),
    correction: correction && correctionOf(version, correction),
    madeUp: correction === null && state !== 'earned' ? label('ui.score.detail.madeUp') : null,
    open: opened.criterion === criterion,
    toggle: open => setOpened(current => (open ? { ...current, criterion } : { ...current, criterion: current.criterion === criterion ? null : current.criterion }))
  });
  const summaryOf = (family: string, toDo: number, earned: boolean) => {
    if (toDo === 0) {
      return label(`ui.score.family.${earned ? 'earned' : 'nothing'}`);
    }
    return label(`ui.score.family.${family === 'bonus' ? 'extra' : 'toDo'}.${toDo === 1 ? 'one' : 'many'}`, toDo);
  };
  const openable = (version: string, family: string, criteria: CriterionLine[]): FamilyLine['detail'] => {
    const earned = criteria.every(({ state }) => state === 'earned');
    return {
      summary: summaryOf(family, criteria.filter(({ correction }) => correction !== null).length, earned),
      earned,
      criteria: criteria.map(criterionOf(version)),
      note: family === 'bonus' ? label('ui.score.absent') : null,
      open: opened.family === family,
      toggle: open => setOpened(current => (open ? { ...current, family } : { ...current, family: current.family === family ? null : current.family }))
    };
  };
  const detailOf = (score: ContractScore) => {
    const families = criterionFamilies(score);
    const best = correctionsOf(score)?.[0];
    const home = families.find(({ criteria }) => criteria?.some(({ criterion }) => criterion === best?.criterion))?.family ?? null;
    return {
      first: best ? {
        criterion: best.criterion,
        text: textOf(best),
        gains: gainsOf(best),
        unlocks: unlocksOf(best),
        show: () => setOpened({ family: home, criterion: best.criterion })
      } : null,
      families: families.map(({ family, points, criteria }): FamilyLine => ({
        family,
        name: label(`ui.score.family.${family}`),
        points: barsOf(points),
        detail: criteria && openable(score.version, family, criteria)
      }))
    };
  };
  return {
    label,
    score: read && {
      standings: AUDIENCES.map(standingOf(read)),
      reasons: reasonsOf(read),
      scored: label('ui.score.scored', read.version, ...(dayAndTime(read.scoredAt) ?? [])),
      moves: movesOf(moveLines(label, read.moves ?? [])),
      ...detailOf(read),
      withheld: read.improvements === null
    }
  };
}
