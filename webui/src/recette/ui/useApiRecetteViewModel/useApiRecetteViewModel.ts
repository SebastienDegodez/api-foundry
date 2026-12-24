// The ViewModel of the recette address of an API (FR-502), a card of its page: the address its owner team declared, or that
// there is none; the command that calls it and the variable of the secret; the journal of its decisions; and, for the owner team
// only, the form that declares, changes or withdraws it, disabled with the right missing for a member who does not manage its
// APIs. Foundry refuses anyone else, and an address no secret may be sent to, a
// refusal the shell shows, the text typed kept so that it can be mended; a failed reading leaves the card hidden and the rest of
// the page shown; an answer is dropped when it is no longer the one asked for (another API, a new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiRecette } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { RecetteGateway } from '../../application/RecetteGateway';
import { cutCode, declareRecette, decisionLine, readApiRecette, secretVariable, withdrawRecette, type SentencePart } from '../../application/recette';

export type ApiRecetteViewModelInput = {
  api: RecetteGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type RecetteForm = {
  // What is typed, the address in force until the owner team changes it.
  typed: string;
  canSave: boolean;
  canWithdraw: boolean;
  busy: boolean;
  // Why a member of the owner team who does not manage its APIs cannot change it; null when they may.
  missingRight: string | null;
};

export type ApiRecetteViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Shown once read.
  shown: boolean;
  address: string | null;
  // Why there is no address: none declared, or that of a team that no longer owns the API.
  none: string;
  // « foundry call acme-payments … --target recette ».
  command: SentencePart[];
  // Where each person puts their secret.
  secret: SentencePart[];
  // What the address is for.
  lead: SentencePart[];
  // The decisions, the most recent first, each known by its instant.
  journal: { at: string; line: string }[];
  // For the owner team only; disabled for a member who does not manage its APIs.
  form: RecetteForm | null;
  // What the last action did, told to a screen reader too; empty before one.
  done: string;
  type: (text: string) => void;
  save: () => void;
  withdraw: () => void;
};

export function useApiRecetteViewModel({ api, name, labels, onRefusal }: ApiRecetteViewModelInput): ApiRecetteViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [read, setRead] = useState<ApiRecette | null>(null);
  const [draft, setDraft] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [done, setDone] = useState<'saved' | 'withdrawn' | null>(null);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setRead(null);
    setDraft(null);
    setBusy(false);
    setDone(null);
    readApiRecette(api, name).then(answer => {
      if (thisReading === reading.current) {
        setRead(answer);
      }
    }, () => undefined);
    return () => {
      reading.current++;
    };
  }, [api, name]);

  const address = read?.address ?? null;
  const variable = secretVariable(name);
  const cut = (key: string, ...parameters: unknown[]) => cutCode(label(key, ...parameters), variable);
  const typed = draft ?? address ?? '';
  const allowed = read !== null && read.team !== null && !busy;
  const form = read && (read.team ?? read.missingRightIn) !== null
    ? {
      typed,
      canSave: allowed && typed.trim() !== '' && typed.trim() !== address,
      canWithdraw: allowed && address !== null,
      busy,
      missingRight: read.missingRightIn && label('ui.manage.missing', read.missingRightIn)
    }
    : null;

  const decide = (asked: Promise<ApiRecette>, outcome: 'saved' | 'withdrawn') => {
    const thisReading = reading.current;
    setBusy(true);
    setDone(null);
    onRefusal(null);
    asked.then(answer => {
      if (thisReading === reading.current) {
        setRead(answer);
        setDraft(null);
        setBusy(false);
        setDone(outcome);
      }
    }, error => {
      if (thisReading === reading.current) {
        setBusy(false);
        reportRefusal(refusalOf(error));
      }
    });
  };

  return {
    label,
    shown: read !== null,
    address,
    none: read?.lapsed ? label('ui.recette.lapsed', read.lapsed) : label('ui.recette.none'),
    command: cut('ui.recette.command', name),
    secret: cut('ui.recette.secret', variable),
    lead: cut('ui.recette.lead'),
    journal: (read?.decisions ?? []).map(decision => ({ at: decision.at, line: decisionLine(labels, decision) })),
    form,
    done: done ? label(`ui.recette.${done}`) : '',
    type: text => {
      setDraft(text);
      setDone(null);
    },
    save: () => {
      if (form?.canSave) {
        decide(declareRecette(api, name, typed), 'saved');
      }
    },
    withdraw: () => {
      if (form?.canWithdraw) {
        decide(withdrawRecette(api, name), 'withdrawn');
      }
    }
  };
}
