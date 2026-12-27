// The ViewModel of the points of a contract, first in the tab « Qualité » of the page of its API: its points for the agents
// and for the humans, the version scored and when, and, for its owner team only, the points of each criterion. Nothing is
// shown until Foundry answers, nor for an API without points, nor when the reading fails: the rest of the tab stays shown.
// An answer is dropped once the screen shows another API or is closed.
import { useCallback, useEffect, useState } from 'react';
import type { AudienceScore, ContractScore, CriterionPoints } from '../../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import { criterionFamilies, readContractScore } from '../../application/contractScore';
import type { ContractScoreGateway } from '../../application/ContractScoreGateway';

export type ContractScoreViewModelInput = {
  api: ContractScoreGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
};

export type ContractScoreViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // None until read, and for an API without points.
  score: {
    // « Agents : 62 / 120 », then « Humains : 56 / 105 », each with its status (« Base · 51 % »), the reasons that keep it
    // under the one its points give, and the width of its bar.
    totals: { key: 'agents' | 'humans'; text: string; status: string; limits: string[]; width: string }[];
    // « Version 1.0, notée le 2026-12-27 à 10:00 ».
    scored: string;
    // The families of criteria (« Comprendre »), each with its lines; empty for who only reads the totals.
    families: { family: string; name: string; criteria: { criterion: string; name: string; agents: string; humans: string }[] }[];
  } | null;
};

export function useContractScoreViewModel({ api, name, labels }: ContractScoreViewModelInput): ContractScoreViewModel {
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

  const totalOf = (key: 'agents' | 'humans', { earned, possible, percent, status, limits }: AudienceScore) => ({
    key,
    text: label(`ui.score.${key}`, earned, possible),
    status: label('ui.score.status', label(`ui.score.status.${status}`), percent),
    limits: limits.map(reason => label(`ui.score.limit.${reason}`)),
    width: `${percent}%`
  });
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
      families: criterionFamilies(read).map(({ family, lines }) => ({
        family,
        name: label(`ui.score.family.${family}`),
        criteria: lines.map(({ criterion, agents, humans }) =>
          ({ criterion, name: label(`ui.score.criterion.${criterion}`), agents: points(agents), humans: points(humans) }))
      }))
    }
  };
}
