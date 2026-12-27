// The ViewModel of what Foundry and Microcks add to an API, under the points of its contract: the total for the company, the
// points of each need for its owner team only. Nothing is shown until Foundry answers, nor when it has nothing to tell, nor
// when the reading fails: a total is never told as +0 for want of an answer, and the rest of the tab stays shown. An answer is
// dropped once the screen shows another API or is closed.
import { useCallback, useEffect, useState } from 'react';
import type { Contribution } from '../../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { readContribution } from '../../application/contribution';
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
    // None for who only reads the total.
    needs: { need: string; name: string; points: string }[] | null;
  } | null;
};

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

  return {
    label,
    contribution: read && {
      title: label('ui.contribution.title', read.earned),
      needs: read.needs?.map(({ need, earned, possible }) =>
        ({ need, name: label(`ui.contribution.need.${need}`), points: label('ui.score.points', earned, possible) })) ?? null
    }
  };
}
