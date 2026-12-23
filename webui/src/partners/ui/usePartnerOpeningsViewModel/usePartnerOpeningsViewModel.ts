// The ViewModel of the « Partenaires » tab of the page of an API (FR-601, principle 7): each partner company the platform
// declares and whether the API is open to it; for a member of its owner team, the move to open or close it to each; what is
// masked from every partner (FR-602), the lifting of each mask and the choice of an operation, a field or an example to mask;
// and the journal of its decisions, who, when, which company or which mask. Foundry refuses anyone else « réservé à l'équipe propriétaire », a
// refusal the shell shows; an answer is dropped when it is no longer the one asked for (another API, a new gateway, or the
// end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { MaskableOperation, PartnerMaskMove, PartnerOpenings } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { PartnerOpeningsGateway } from '../../application/PartnersGateway';
import {
  decidePartnerMask, journalLines, maskLines, maskMove, operationChoices, partGroups, WHOLE, type MaskChoice, type MaskLine, type MaskPartGroup
} from '../../application/masks';
import { decidePartnerOpening, partnerRows, readPartnerOpenings, type DecisionLine, type PartnerRow } from '../../application/partners';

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
  // « Inès · 2026-12-10 · Lumen Bank · ouverture », « Inès · masque methods.delete · 2026-12-14 10:05 », the most recent first.
  journal: DecisionLine[];
  // What no partner sees, for anyone of the company; its owner team alone may lift a mask or put one.
  masks: MaskLine[];
  lift: (line: MaskLine) => void;
  masking: MaskingViewModel;
};

export type MaskingViewModel = {
  // The operations partners see; none when the contract in force describes none, or when all are masked.
  operations: MaskChoice[];
  operation: string;
  chooseOperation: (operation: string) => void;
  // The whole operation first, then its fields and its examples, by group; a field a request requires cannot be chosen.
  groups: MaskPartGroup[];
  part: string;
  choosePart: (part: string) => void;
  mask: () => void;
};

// The operation and the part a person chose to mask: the first operation, whole, until they choose, and once their choice is
// no longer there.
type Choice = { operation: string; part: string };
const FIRST: Choice = { operation: '', part: WHOLE };

export function usePartnerOpeningsViewModel({ api, name, labels, onRefusal }: PartnerOpeningsViewModelInput): PartnerOpeningsViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [openings, setOpenings] = useState<PartnerOpenings | null>(null);
  const [busy, setBusy] = useState(false);
  const [choice, setChoice] = useState(FIRST);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setOpenings(null);
    setBusy(false);
    setChoice(FIRST);
    readPartnerOpenings(api, name).then(read => {
      if (thisReading === reading.current) {
        setOpenings(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    return () => {
      reading.current++;
    };
  }, [api, name]);

  // A move of the owner team, one at a time: the answer is the tab as it now is.
  const send = (move: () => Promise<PartnerOpenings>) => {
    if (busy || !openings?.changeable) {
      return;
    }
    const thisReading = reading.current;
    setBusy(true);
    onRefusal(null);
    move().then(answer => {
      if (thisReading === reading.current) {
        setOpenings(answer);
        setChoice(({ operation }) => ({ operation, part: WHOLE }));
        setBusy(false);
      }
    }, error => {
      if (thisReading === reading.current) {
        setBusy(false);
        reportRefusal(refusalOf(error));
      }
    });
  };
  const sendMask = (move: PartnerMaskMove) => send(() => decidePartnerMask(api, name, move));
  const operation: MaskableOperation | undefined = openings?.maskable.find(maskable => maskable.operation === choice.operation) ?? openings?.maskable[0];
  const part = operation?.operation === choice.operation ? choice.part : WHOLE;

  return {
    label,
    shown: openings !== null,
    rows: openings ? partnerRows(labels, openings) : [],
    changeable: openings?.changeable ?? false,
    busy,
    journal: openings ? journalLines(labels, openings) : [],
    decide: (company, open) => send(() => decidePartnerOpening(api, name, company, open)),
    masks: openings ? maskLines(labels, openings) : [],
    lift: line => sendMask(line.lift),
    masking: {
      operations: openings ? operationChoices(openings) : [],
      operation: operation?.operation ?? '',
      chooseOperation: chosen => setChoice({ operation: chosen, part: WHOLE }),
      groups: operation ? partGroups(labels, operation) : [],
      part,
      choosePart: chosen => setChoice({ operation: operation?.operation ?? '', part: chosen }),
      mask: () => operation && sendMask(maskMove(operation, part))
    }
  };
}
