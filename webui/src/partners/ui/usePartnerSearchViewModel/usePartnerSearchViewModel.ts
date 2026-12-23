// The ViewModel of the search of the « Portail partenaires » (FR-106, FR-602): what the person types finds an API, an operation
// or a field open to their company, each a link to its page; « Aucun résultat pour « methods.delete » » for a name that is not
// open, that is masked or that exists nowhere, the same words for all. Foundry is asked once the person stops typing, not at each
// key; any refusal goes to the shell. An answer that comes after the text changed is dropped.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { PartnerSearch } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { PartnerPortalGateway } from '../../application/PartnersGateway';
import { partnerFindings, searchPartnerCatalogue, type PartnerFinding } from '../../application/partners';

export type PartnerSearchViewModelInput = { api: PartnerPortalGateway; labels: Labels; onRefusal: (refusal: Refusal | null) => void };

export type PartnerSearchViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  text: string;
  type: (text: string) => void;
  findings: PartnerFinding[];
  // What a screen reader hears of the search: how many results, more than shown, or none.
  status: string;
};

// How long the person stops typing before Foundry is asked, in milliseconds.
export const TYPING_PAUSE = 300;

type Answer = { text: string; found: PartnerSearch };

export function usePartnerSearchViewModel({ api, labels, onRefusal }: PartnerSearchViewModelInput): PartnerSearchViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [text, setText] = useState('');
  const [answer, setAnswer] = useState<Answer | null>(null);
  const typed = text.trim();

  useEffect(() => {
    if (typed === '') {
      return;
    }
    let current = true;
    const pause = setTimeout(() => {
      reportRefusal(null);
      searchPartnerCatalogue(api, typed).then(
        found => current && setAnswer({ text: typed, found }),
        error => current && reportRefusal(refusalOf(error))
      );
    }, TYPING_PAUSE);
    return () => {
      current = false;
      clearTimeout(pause);
    };
  }, [api, typed]);

  const found = answer?.text === typed && typed !== '' ? answer.found : null;
  const status = () => {
    if (found === null) {
      return '';
    }
    if (found.total === 0) {
      return label('ui.search.noneFor', typed);
    }
    return found.total > found.results.length
      ? label('ui.search.more', found.results.length, found.total) : label('ui.partnerPortal.search.found', found.total);
  };
  return {
    label,
    text,
    type: setText,
    findings: found === null ? [] : partnerFindings(labels, found),
    status: status()
  };
}
