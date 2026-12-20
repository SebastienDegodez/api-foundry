// The ViewModel of the « Partenaires » tab of the page of an API (FR-601, principle 7): each partner company the platform
// declares and whether the API is open to it; for a member of its owner team, the move to open or close it to each; and the
// journal of its decisions, who, when, which company. Foundry refuses anyone else « réservé à l'équipe propriétaire », a
// refusal the shell shows; an answer is dropped when it is no longer the one asked for (another API, a new gateway, or the
// end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { PartnerOpenings } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { PartnerOpeningsGateway } from '../../application/PartnersGateway';
import { decidePartnerOpening, decisionLines, partnerRows, readPartnerOpenings, type DecisionLine, type PartnerRow } from '../../application/partners';

export type PartnerOpeningsViewModelInput = {
  api: PartnerOpeningsGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type PartnerOpeningsViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Shown once read.
  shown: boolean;
  rows: PartnerRow[];
  // Whether the person, of the owner team, may open or close the API: the moves are shown to them alone.
  changeable: boolean;
  // While a move is sent, every move waits.
  busy: boolean;
  decide: (company: string, open: boolean) => void;
  // « Inès · 2026-12-10 10:00 · Lumen Bank · ouverture », the most recent first.
  journal: DecisionLine[];
};

export function usePartnerOpeningsViewModel({ api, name, labels, onRefusal }: PartnerOpeningsViewModelInput): PartnerOpeningsViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [openings, setOpenings] = useState<PartnerOpenings | null>(null);
  const [busy, setBusy] = useState(false);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setOpenings(null);
    setBusy(false);
    readPartnerOpenings(api, name).then(read => {
      if (thisReading === reading.current) {
        setOpenings(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    return () => {
      reading.current++;
    };
  }, [api, name]);

  return {
    label,
    shown: openings !== null,
    rows: openings ? partnerRows(labels, openings) : [],
    changeable: openings?.changeable ?? false,
    busy,
    journal: openings ? decisionLines(labels, openings) : [],
    decide: (company, open) => {
      if (busy || !openings?.changeable) {
        return;
      }
      const thisReading = reading.current;
      setBusy(true);
      onRefusal(null);
      decidePartnerOpening(api, name, company, open).then(answer => {
        if (thisReading === reading.current) {
          setOpenings(answer);
          setBusy(false);
        }
      }, error => {
        if (thisReading === reading.current) {
          setBusy(false);
          reportRefusal(refusalOf(error));
        }
      });
    }
  };
}
