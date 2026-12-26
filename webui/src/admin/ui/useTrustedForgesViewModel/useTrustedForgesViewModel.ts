// The ViewModel of the trusted forges in the Administration (EP-007): the organisations of Azure DevOps declared, the form that
// declares one by its name and its identifier, the window that confirms a withdrawal, and the journal. A person who does not
// administer the instance sees nothing of the zone. Foundry asks the issuer of the organisation: its refusal is written under the
// form, which stays filled, and tied to the field it is about.
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { isNotTheirs } from '../../../shared/application/personalTokens';
import type { ConfirmationViewModel } from '../../../shared/ConfirmationWindow/ConfirmationWindow';
import type { TrustedForge, TrustedForges } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';

export type TrustedForgesViewModelInput = { api: Pick<AdminGateway, 'trustedForges' | 'declareForge' | 'withdrawForge'>; labels: Labels };

export type ForgeField = 'name' | 'identifier';

export type TrustedForgesViewModel = {
  label: Label;
  nodeOf: (...keys: string[]) => FocusNode;
  // Null when Foundry cannot read them: nothing is declared nor withdrawn then.
  rows: { id: string; text: string; withdraw: () => void }[] | null;
  // Why they cannot be read.
  refusal: string | null;
  // What Foundry does, then what it did; empty before.
  said: string;
  form: {
    name: string;
    typeName: (name: string) => void;
    identifier: string;
    typeIdentifier: (identifier: string) => void;
    // While Foundry asks the issuer, the fields keep what was asked, and the button does nothing more but keeps the focus.
    declaring: boolean;
    ready: boolean;
    declare: (event: FormEvent) => void;
    refusal: string | null;
    // The field the refusal is about; null when it is about neither.
    refused: ForgeField | null;
  };
  confirmation: ConfirmationViewModel | null;
  journal: { key: string; what: string; trace: string }[];
};

const BLANK = { name: '', identifier: '' };
const TITLE = 'title';
const ABOUT: Record<string, ForgeField> = {
  ForgeOrganisationNameUnreadable: 'name',
  ForgeOrganisationNameTaken: 'name',
  ForgeOrganisationIdUnreadable: 'identifier',
  ForgeOrganisationAlreadyDeclared: 'identifier',
  ForgeOrganisationNotFound: 'identifier',
  ForgeIssuerMismatch: 'identifier'
};
const buttonOf = (organisation: string) => `withdraw ${organisation}`;

export function useTrustedForgesViewModel({ api, labels }: TrustedForgesViewModelInput): TrustedForgesViewModel | null {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const { nodeOf, focusOn } = useFocus();
  const [read, setRead] = useState<TrustedForges | null>(null);
  const [unread, setUnread] = useState<Refusal | null>(null);
  const [typed, setTyped] = useState(BLANK);
  const [declaring, setDeclaring] = useState(false);
  const [refused, setRefused] = useState<Refusal | null>(null);
  const [said, setSaid] = useState('');
  const [open, setOpen] = useState<TrustedForge | null>(null);
  const [withdrawing, setWithdrawing] = useState(false);
  const [kept, setKept] = useState<Refusal | null>(null);
  // The last reading or decision asked for: the answer of an older one is dropped.
  const scope = useRef(0);

  const reload = useCallback(() => {
    const mine = ++scope.current;
    api.trustedForges().then(answer => {
      if (mine === scope.current) {
        setRead(answer);
        setUnread(null);
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        setRead(null);
        setUnread(refusalOf(error));
      }
    });
  }, [api]);
  useEffect(() => {
    reload();
    return () => {
      scope.current++;
    };
  }, [reload]);
  if (!read && (!unread || isNotTheirs(unread.reason))) {
    return null;
  }

  // One decision; its answer replaces what is shown. Once refused, the list is read again: another administrator may have decided.
  const decide = (decision: Promise<TrustedForges>, done: () => void, notDone: (refusal: Refusal) => void) => {
    const mine = ++scope.current;
    setSaid('');
    decision.then(answer => {
      if (mine === scope.current) {
        setRead(answer);
        done();
        focusOn(TITLE);
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        notDone(refusalOf(error));
        reload();
      }
    });
  };
  const ready = typed.name.trim() !== '' && typed.identifier.trim() !== '';
  const declare = (event: FormEvent) => {
    event.preventDefault();
    if (declaring || !ready) {
      return;
    }
    const name = typed.name.trim();
    setDeclaring(true);
    setRefused(null);
    decide(api.declareForge(name, typed.identifier.trim()), () => {
      setTyped(BLANK);
      setDeclaring(false);
      setSaid(label('ui.admin.forges.said.declared', name));
    }, refusal => {
      setDeclaring(false);
      setRefused(refusal);
      focusOn(ABOUT[refusal.reason ?? ''] ?? 'declare');
    });
  };
  const type = (change: Partial<typeof BLANK>) => {
    setTyped({ ...typed, ...change });
    setRefused(null);
    setSaid('');
  };
  const withdraw = ({ name, organisation }: TrustedForge) => {
    if (withdrawing) {
      return;
    }
    setWithdrawing(true);
    setKept(null);
    decide(api.withdrawForge(organisation), () => {
      setOpen(null);
      setSaid(label('ui.admin.forges.said.withdrawn', name));
    }, refusal => {
      setWithdrawing(false);
      setKept(refusal);
    });
  };
  // The answer of a declaration on its way is waited for before anything is withdrawn.
  const ask = (forge: TrustedForge) => {
    if (!declaring) {
      setOpen(forge);
      setWithdrawing(false);
      setKept(null);
      setSaid('');
    }
  };
  return {
    label,
    nodeOf,
    rows: read?.forges.map(forge => ({
      id: forge.organisation,
      text: label('ui.admin.forges.line', forge.forge, forge.name, forge.issuer, forge.person),
      withdraw: () => ask(forge)
    })) ?? null,
    refusal: unread && refusalText(labels, unread),
    said: declaring ? label('ui.admin.forges.declaring') : said,
    form: {
      name: typed.name,
      typeName: name => type({ name }),
      identifier: typed.identifier,
      typeIdentifier: identifier => type({ identifier }),
      declaring,
      ready,
      declare,
      refusal: refused && refusalText(labels, refused),
      refused: ABOUT[refused?.reason ?? ''] ?? null
    },
    confirmation: open && {
      title: label('ui.admin.forges.withdraw.title', open.name),
      loss: label('ui.admin.forges.withdraw.loss', open.name, open.organisation),
      consequence: label('ui.admin.forges.withdraw.consequence'),
      cancelLabel: label('ui.admin.forges.cancel'),
      deciding: withdrawing,
      refusal: kept && refusalText(labels, kept),
      confirm: () => withdraw(open),
      cancel: () => {
        setOpen(null);
        focusOn(buttonOf(open.organisation), TITLE);
      }
    },
    journal: (read?.decisions ?? []).map((decision, index, all) => ({
      key: String(all.length - index),
      what: label(`ui.admin.forges.journal.${decision.declared ? 'declared' : 'withdrawn'}`, decision.name, decision.organisation),
      trace: label('ui.admin.spaces.journal.trace', decision.person, dayAndTime(decision.at)?.[0] ?? decision.at)
    }))
  };
}
