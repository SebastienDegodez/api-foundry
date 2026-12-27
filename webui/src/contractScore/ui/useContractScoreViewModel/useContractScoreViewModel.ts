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
    // « Agents : 26 / 55 », then « Humains : 25 / 60 », each with the width of its bar.
    totals: { key: 'agents' | 'humans'; text: string; width: string }[];
    // « Version 1.0, notée le 2026-12-27 à 10:00 ».
    scored: string;
    // The families of criteria (« Comprendre »), each with its lines; empty for who only reads the totals.
    families: { family: string; name: string; criteria: { criterion: string; name: string; agents: string; humans: string }[] }[];
  } | null;
};

const widthOf = ({ earned, possible }: AudienceScore) => (possible === 0 ? '0%' : `${(earned / possible) * 100}%`);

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

  const points = (counted: CriterionPoints | null) =>
    (counted ? label('ui.score.points', counted.earned, counted.possible) : label('ui.score.notCounted'));
  return {
    label,
    score: read && {
      totals: (['agents', 'humans'] as const).map(key => ({ key, text: label(`ui.score.${key}`, read[key].earned, read[key].possible), width: widthOf(read[key]) })),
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
