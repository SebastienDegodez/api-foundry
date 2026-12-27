// The ViewModel of what Foundry and Microcks add to an API, under the points of its contract: the total for the company, the
// points of each need for its owner team only, and why the total moved. Nothing is shown until Foundry answers, nor when it has nothing to tell, nor
// when the reading fails: a total is never told as +0 for want of an answer, and the rest of the tab stays shown. An answer is
// dropped once the screen shows another API or is closed.
import { useCallback, useEffect, useState } from 'react';
import type { Contribution, ContributionMove } from '../../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import { readContribution } from '../../application/contribution';
import { changeOf } from '../../application/scoreMoves';
import type { ContributionGateway } from '../../application/ContributionGateway';

export type ContributionViewModelInput = {
  api: ContributionGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
};

export type ContributionViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // None until read, and when there is nothing to read.
  contribution: {
    // « Avec Foundry et Microcks : +5 ».
    title: string;
    // « Sur 40 points possibles. ».
    outOf: string;
    // « Dernier trafic comparé au contrat : le 2026-12-26 à 09:00. »; none when it never was.
    compared: string | null;
    // None for who only reads the total.
    needs: { need: string; name: string; points: string }[] | null;
    // Why the total moved, the most recent first; empty while it never did.
    moves: ContributionMoveLine[];
  } | null;
};

// « 2026-12-28 à 10:00 · Foundry ou Microcks », « +5 → +10 », then, for the owner team alone, each need that moved: « Un mock
// répond pour chaque opération : +5 ».
export type ContributionMoveLine = { at: string; title: string; short: string; needs: string[] };

export function useContributionViewModel({ api, name, labels }: ContributionViewModelInput): ContributionViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [read, setRead] = useState<Contribution | null>(null);

  useEffect(() => {
    let open = true;
    setRead(null);
    readContribution(api, name).then(answer => {
      if (open) {
        setRead(answer);
      }
    }, () => undefined);
    return () => {
      open = false;
    };
  }, [api, name]);

  const compared = dayAndTime(read?.trafficComparedAt ?? null);
  // The total; what it is out of when that alone moved; the needs may move and leave both, one making up for another.
  const shortOf = ({ from, to }: ContributionMove): string => {
    if (from.earned !== to.earned) {
      return label('ui.score.moves.short.standing', label('ui.score.bonus', from.earned), label('ui.score.bonus', to.earned));
    }
    return from.possible === to.possible ? label('ui.score.moves.same')
      : label('ui.score.moves.short.standing', label('ui.score.points', from.earned, from.possible), label('ui.score.points', to.earned, to.possible));
  };
  const moveOf = (move: ContributionMove): ContributionMoveLine => ({
    at: move.at,
    title: [label('ui.score.moves.when', ...(dayAndTime(move.at) ?? [])), label('ui.contribution.moves.cause')].join(' · '),
    short: shortOf(move),
    needs: (move.needs ?? []).map(moved => label('ui.score.moves.criterion', label(`ui.contribution.need.${moved.need}`), changeOf(label, moved)))
  });
  return {
    label,
    contribution: read && {
      title: label('ui.contribution.title', read.earned),
      outOf: label('ui.contribution.outOf', read.possible),
      compared: compared && label('ui.contribution.compared', ...compared),
      needs: read.needs?.map(({ need, earned, possible }) =>
        ({ need, name: label(`ui.contribution.need.${need}`), points: label('ui.score.points', earned, possible) })) ?? null,
      moves: (read.moves ?? []).map(moveOf)
    }
  };
}
