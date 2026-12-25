// The ViewModel of the « Partenaires » tab of the page of an API (FR-601, principle 7): each partner company the platform
// declares and whether the API is open to it; for who manages the partners of its owner team, the move to open or close it to each, disabled with its
// reason for the other members; what is
// masked from every partner (FR-602), the lifting of each mask and the choice of an operation, a field or an example to mask;
// and the journal of its decisions, who, when, which company or which mask. Foundry refuses anyone else, a
// refusal the shell shows; an answer is dropped when it is no longer the one asked for (another API, a new gateway, or the
// end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { MaskableOperation, MaskableParts, PartnerOpenings } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { PartnerOpeningsGateway } from '../../application/PartnersGateway';
import {
  decidePartnerMask, decisionText, journalLines, maskDecision, maskLines, operationChoices, partGroups, readMaskableParts, WHOLE, guidesWithheldText, withheldText,
  type MaskChoice, type MaskDecision, type MaskLine, type MaskPartGroup
} from '../../application/masks';
import { answerPartnerProposal, decidePartnerOpening, partnerRows, readPartnerOpenings, type DecisionLine, type PartnerRow } from '../../application/partners';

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
  // Whether the person may open or close the API.
  changeable: boolean;
  // « Il vous manque le droit « Partenaires : Gérer » dans payments-team »: the moves are shown, disabled; none for anyone else.
  missingRight: string | null;
  // While a move is sent, every move waits.
  busy: boolean;
  decide: (company: string, open: boolean) => void;
  // « Confirmer » and « Écarter » of a company that came back by an import, and what a screen reader hears once answered.
  answer: (row: PartnerRow, confirmed: boolean) => void;
  answered: string;
  // Whether a company awaits an answer: what « à confirmer » means is then said.
  awaiting: boolean;
  // The title of the tab, where the focus goes when the buttons pressed are gone.
  titleNode: FocusNode;
  // « Inès · 2026-12-10 · Lumen Bank · ouverture », « Inès · masque methods.delete · 2026-12-14 10:05 », the most recent first.
  journal: DecisionLine[];
  // What no partner sees, for anyone of the company; who manages the partners alone may lift a mask or put one.
  masks: MaskLine[];
  // « Textes que les partenaires ne lisent plus, parce qu'ils nomment ce qui est masqué : 3 », for the owner team; none when none.
  withheld: string | null;
  guidesWithheld: string | null;
  lift: (line: MaskLine) => void;
  // What a screen reader hears once a mask is put or lifted; empty before.
  status: string;
  // The heading, where the focus goes when the button pressed is gone.
  headingNode: FocusNode;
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
  // The button that masks, which keeps the focus.
  submitNode: FocusNode;
};

// The operation and the part a person chose to mask: the first operation, whole, until they choose, and once their choice is
// no longer there.
type Choice = { operation: string; part: string };
const FIRST: Choice = { operation: '', part: WHOLE };
// The parts of an operation, as the tab then was: read again once it changes.
type Parts = { of: PartnerOpenings; read: MaskableParts };

export function usePartnerOpeningsViewModel({ api, name, labels, onRefusal }: PartnerOpeningsViewModelInput): PartnerOpeningsViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [openings, setOpenings] = useState<PartnerOpenings | null>(null);
  const [busy, setBusy] = useState(false);
  const [choice, setChoice] = useState(FIRST);
  const [parts, setParts] = useState<Parts | null>(null);
  const [done, setDone] = useState<MaskDecision | null>(null);
  const [answered, setAnswered] = useState('');
  const { nodeOf, focusOn } = useFocus();
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setOpenings(null);
    setBusy(false);
    setChoice(FIRST);
    setDone(null);
    setAnswered('');
    readPartnerOpenings(api, name).then(read => {
      if (thisReading === reading.current) {
        setOpenings(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    return () => {
      reading.current++;
    };
  }, [api, name]);

  const operation: MaskableOperation | undefined = openings?.maskable.find(maskable => maskable.operation === choice.operation) ?? openings?.maskable[0];
  const chosen = operation?.operation;

  // The parts of the operation chosen, one operation at a time: a large contract has thousands of fields.
  useEffect(() => {
    if (openings === null || chosen === undefined) {
      return;
    }
    let current = true;
    readMaskableParts(api, name, chosen).then(read => current && setParts({ of: openings, read }), error => current && reportRefusal(refusalOf(error)));
    return () => {
      current = false;
    };
  }, [api, name, chosen, openings]);

  // A move of the owner team, one at a time: the answer is the tab as it now is.
  const send = (move: () => Promise<PartnerOpenings>, onDone: () => void = () => {}) => {
    if (busy || !openings?.changeable) {
      return;
    }
    const thisReading = reading.current;
    setBusy(true);
    setDone(null);
    setAnswered('');
    onRefusal(null);
    move().then(answer => {
      if (thisReading === reading.current) {
        setOpenings(answer);
        setChoice(({ operation }) => ({ operation, part: WHOLE }));
        setBusy(false);
        onDone();
      }
    }, error => {
      if (thisReading === reading.current) {
        setBusy(false);
        reportRefusal(refusalOf(error));
      }
    });
  };
  const answer = (row: PartnerRow, confirmed: boolean) => send(() => answerPartnerProposal(api, name, row.company, confirmed), () => {
    setAnswered(label(`ui.partners.answered.${confirmed ? 'confirmed' : 'dismissed'}`, row.name));
    focusOn('title');
  });
  // Said once done, the focus kept near what was pressed: the button of a lifted mask is gone, the form too once all is masked.
  const sendMask = (decision: MaskDecision) => send(() => decidePartnerMask(api, name, decision.move), () => {
    setDone(decision);
    focusOn(...(decision.move.masked ? ['submit'] : []), 'heading');
  });
  const read = parts !== null && parts.of === openings && parts.read.operation === chosen ? parts.read : null;
  const part = chosen === choice.operation ? choice.part : WHOLE;

  return {
    label,
    shown: openings !== null,
    rows: openings ? partnerRows(labels, openings) : [],
    changeable: openings?.changeable ?? false,
    missingRight: openings?.missingRightIn ? label('ui.partners.missing', openings.missingRightIn) : null,
    busy,
    journal: openings ? journalLines(labels, openings) : [],
    decide: (company, open) => send(() => decidePartnerOpening(api, name, company, open)),
    answer,
    answered,
    awaiting: openings?.companies.some(company => company.awaiting) ?? false,
    titleNode: nodeOf('title'),
    masks: openings ? maskLines(labels, openings) : [],
    withheld: openings ? withheldText(labels, openings) : null,
    guidesWithheld: openings ? guidesWithheldText(labels, openings) : null,
    lift: line => sendMask(line.lift),
    status: done ? decisionText(labels, done) : '',
    headingNode: nodeOf('heading'),
    masking: {
      operations: openings ? operationChoices(openings) : [],
      operation: chosen ?? '',
      chooseOperation: other => setChoice({ operation: other, part: WHOLE }),
      groups: read ? partGroups(labels, read) : [],
      part,
      choosePart: other => setChoice({ operation: chosen ?? '', part: other }),
      mask: () => operation && sendMask(maskDecision(operation, read, part)),
      submitNode: nodeOf('submit')
    }
  };
}
