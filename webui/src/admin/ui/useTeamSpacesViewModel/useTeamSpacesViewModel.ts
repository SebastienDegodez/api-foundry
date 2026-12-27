// The ViewModel of the team spaces in the Administration (A2.2): each one Foundry knows, « name · identifier », the form that
// creates one, the one that renames one, and the journal of these decisions. Offered to an administrator of the instance only.
// Foundry decides what it admits; a refusal is written under the form it answers, whose fields stay filled.
import { useCallback, useEffect, useEffectEvent, useRef, useState, type FormEvent } from 'react';
import type { SpaceDecision, TeamSpaces } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { spaceChoices, type SpaceChoice } from '../../../shared/kernel/spaces';
import { dayAndTime } from '../../../shared/kernel/written';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';

export type TeamSpacesViewModelInput = {
  api: Pick<AdminGateway, 'teamSpaces' | 'createTeamSpace' | 'renameTeamSpace'>;
  labels: Labels;
  // A space was created or renamed: the rest of the page may show its name.
  onNamed: () => void;
  // Opens the rights of a space, where its members are named.
  onMembers: (space: string) => void;
  onRefusal: (refusal: Refusal | null) => void;
};

// What a refusal is about: a field of the form, or the whole form.
export type Refused = { text: string; field: 'space' | 'name' | null };

export type TeamSpacesViewModel = {
  label: Label;
  rows: SpaceChoice[];
  empty: string | null;
  members: (space: string) => void;
  rename: (space: string) => void;
  renaming: { title: string; name: string; write: (name: string) => void; ready: boolean; save: (event: FormEvent) => void; cancel: () => void; refusal: Refused | null } | null;
  creation: {
    space: string;
    name: string;
    writeSpace: (space: string) => void;
    writeName: (name: string) => void;
    ready: boolean;
    create: (event: FormEvent) => void;
    refusal: Refused | null;
  };
  // What is said once a space is created: nobody is named in it yet. Empty before.
  created: string;
  journal: { key: string; what: string; trace: string }[];
  nodeOf: (...keys: string[]) => FocusNode;
  // Reads the spaces again: one was archived or restored.
  reload: () => void;
};

const BLANK = { space: '', name: '' };

// The field each refusal is about; any other one is about the whole form.
const FIELDS: Record<string, Refused['field']> = {
  SpaceIdentifierTaken: 'space', SpaceIdentifierReserved: 'space', SpaceIdentifierUnreadable: 'space', SpaceNameUnreadable: 'name'
};

export function useTeamSpacesViewModel({ api, labels, onNamed, onMembers, onRefusal }: TeamSpacesViewModelInput): TeamSpacesViewModel | null {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((error: unknown) => onRefusal(refusalOf(error)));
  const [read, setRead] = useState<TeamSpaces | null>(null);
  const [typed, setTyped] = useState(BLANK);
  const [open, setOpen] = useState<{ space: string; title: string; name: string } | null>(null);
  // A decision is on its way: none other is taken until it is answered.
  const [deciding, setDeciding] = useState(false);
  const [refused, setRefused] = useState<{ form: 'creation' | 'renaming'; refusal: Refusal } | null>(null);
  const [created, setCreated] = useState<string | null>(null);
  const { nodeOf, focusOn } = useFocus();
  // The zone of one API: a new API, or the end of the screen, closes it.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setRead(null);
    api.teamSpaces().then(answer => mine === scope.current && setRead(answer), (error: unknown) => mine === scope.current && reportRefusal(error));
    return () => {
      scope.current++;
    };
  }, [api]);

  if (!read?.manageable) {
    return null;
  }
  // The button of a form stays in use meanwhile, so that it keeps the focus.
  const decide = (form: 'creation' | 'renaming', decision: () => Promise<TeamSpaces>, done: () => void) => {
    if (deciding) {
      return;
    }
    const mine = scope.current;
    setDeciding(true);
    setRefused(null);
    setCreated(null);
    decision().then(answer => {
      onNamed();
      if (mine === scope.current) {
        setRead(answer);
        setDeciding(false);
        done();
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        const refusal = refusalOf(error);
        const field = FIELDS[refusal.reason ?? ''];
        setRefused({ form, refusal });
        setDeciding(false);
        if (field) {
          focusOn(form === 'renaming' ? form : `${form}:${field}`);
        }
      }
    });
  };
  const refusalOn = (form: 'creation' | 'renaming'): Refused | null =>
    (refused?.form === form ? { text: refusalText(labels, refused.refusal), field: FIELDS[refused.refusal.reason ?? ''] ?? null } : null);
  const rows = spaceChoices(read);
  const reload = () => {
    const mine = ++scope.current;
    setDeciding(false);
    api.teamSpaces().then(answer => mine === scope.current && setRead(answer), (error: unknown) => mine === scope.current && onRefusal(refusalOf(error)));
  };
  const close = (space: string) => {
    setOpen(null);
    setRefused(null);
    focusOn(`rename:${space}`);
  };
  return {
    label,
    rows,
    empty: rows.length === 0 ? label('ui.admin.spaces.none') : null,
    members: onMembers,
    rename: space => {
      setRefused(null);
      setOpen({ space, title: label('ui.admin.spaces.rename.title', rows.find(({ id }) => id === space)?.text), name: read.names.find(named => named.space === space)?.name ?? '' });
      focusOn('renaming');
    },
    // The form of a space archived meanwhile goes with it.
    renaming: open && rows.some(({ id }) => id === open.space) ? {
      title: open.title,
      name: open.name,
      write: name => setOpen({ ...open, name }),
      ready: open.name.trim() !== '',
      save: event => {
        event.preventDefault();
        decide('renaming', () => api.renameTeamSpace(open.space, open.name.trim()), () => close(open.space));
      },
      cancel: () => close(open.space),
      refusal: refusalOn('renaming')
    } : null,
    creation: {
      ...typed,
      writeSpace: space => setTyped(before => ({ ...before, space })),
      writeName: name => setTyped(before => ({ ...before, name })),
      ready: typed.space.trim() !== '' && typed.name.trim() !== '',
      create: event => {
        event.preventDefault();
        const space = typed.space.trim();
        decide('creation', () => api.createTeamSpace(space, typed.name.trim()), () => {
          setTyped(BLANK);
          setCreated(space);
          focusOn(`members:${space}`);
        });
      },
      refusal: refusalOn('creation')
    },
    created: created ? label('ui.admin.spaces.created', rows.find(({ id }) => id === created)?.text, created) : '',
    journal: read.decisions.map((decision, index) => ({ key: String(read.decisions.length - index), what: decided(label, decision), trace: label('ui.admin.spaces.journal.trace', decision.person, dayAndTime(decision.at)?.[0] ?? decision.at) })),
    nodeOf,
    reload
  };
}

// « paiements : créé, « Équipe Paiements » », « paiements : « Équipe Paiements » → « Paiements Europe » ».
function decided(label: Label, { space, created, from, to }: SpaceDecision): string {
  return created ? label('ui.admin.spaces.journal.created', space, to) : label('ui.admin.spaces.journal.renamed', space, from ?? label('ui.admin.spaces.journal.noName'), to);
}
