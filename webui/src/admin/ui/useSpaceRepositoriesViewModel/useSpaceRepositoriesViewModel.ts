// The ViewModel of the repositories of one team space in the Administration (A2.8): those it holds, whatever attaches them, the
// form that attaches one, and the journal of these decisions. Foundry decides what it admits: a repository of other spaces is
// refused with their names, archived ones included, and a detachment that takes APIs away from partners with these: the person reads them before they
// confirm; a space or a partner that came since is asked about again.
import { useRef, useState, type FormEvent } from 'react';
import type { SpaceRepositories } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';

export type SpaceRepositoriesViewModelInput = {
  api: Pick<AdminGateway, 'spaceRepositories' | 'attachRepository' | 'detachRepository'>;
  labels: Labels;
  // A repository was attached or detached: its APIs may have another owner.
  onChanged: () => void;
};

// The spaces that own the repository typed, or the partners who lose an API with the one detached, and what becomes of its APIs
// once the person goes on.
export type Confirmation = { asked: string; consequence: string; go: string; confirm: () => void; cancel: () => void };

export type SpaceRepositoriesPanel = {
  space: string;
  title: string;
  // None while Foundry answers.
  rows: { key: string; repository: string; configured: string | null; detach: (() => void) | null; node: FocusNode }[] | null;
  empty: string | null;
  // What becomes of an API that a detachment leaves without a space; none when nothing here can be detached.
  orphans: string | null;
  // Why the repositories cannot be read, or one of them detached.
  refusal: string | null;
  detachment: Confirmation | null;
  // What was just done; empty before.
  said: string;
  form: {
    forge: string;
    forges: { value: string; name: string }[];
    repository: string;
    chooseForge: (forge: string) => void;
    type: (repository: string) => void;
    ready: boolean;
    attach: (event: FormEvent) => void;
    refusal: string | null;
    confirmation: Confirmation | null;
  };
  journal: { key: string; what: string; trace: string }[];
  close: () => void;
};

export type SpaceRepositoriesViewModel = {
  // Opens the repositories of this space, written so.
  open: (space: string, text: string) => void;
  panel: SpaceRepositoriesPanel | null;
  // Closes the repositories of this space, archived meanwhile, if they are the ones open.
  leave: (space: string) => void;
  nodeOf: (...keys: string[]) => FocusNode;
};

const FORGES = ['github', 'azure-devops'];
const BLANK = { forge: 'github', repository: '' };
// The refusals a person may go past, and what each says of the APIs.
const CONSEQUENCES: Record<string, string> = {
  RepositoryAttachedElsewhere: 'ui.admin.spaces.repositories.shared', RepositoryCoveredElsewhere: 'ui.admin.spaces.repositories.taken',
  RepositoryNotedByArchived: 'ui.admin.spaces.repositories.shared.archived', RepositoryCoveredByArchived: 'ui.admin.spaces.repositories.taken.archived'
};

// Its parameters are what the partners lose, as it is read, then the key of each loss, which the person confirms.
const PARTNERS_LOSE_ACCESS = 'PartnersLoseAccess';

type Opened = { space: string; text: string; read: SpaceRepositories | null };
type Named = { forge: string; repository: string };
type Refused = { from: 'list' | 'form'; refusal: Refusal };
const keyOf = ({ forge, repository }: Named) => `${forge}:${repository}`;

export function useSpaceRepositoriesViewModel({ api, labels, onChanged }: SpaceRepositoriesViewModelInput): SpaceRepositoriesViewModel {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const [opened, setOpened] = useState<Opened | null>(null);
  const [typed, setTyped] = useState(BLANK);
  const [refused, setRefused] = useState<Refused | null>(null);
  // The spaces read and confirmed for the repository typed: Foundry asks about the open ones, then about the archived ones.
  const [confirmed, setConfirmed] = useState<string[]>([]);
  // The repository detached last, that a refusal of the list is about.
  const [leaving, setLeaving] = useState<Named>(BLANK);
  const [said, setSaid] = useState('');
  const [deciding, setDeciding] = useState(false);
  const { nodeOf, focusOn } = useFocus();
  // The space opened last: an answer about another one is not shown.
  const scope = useRef(0);

  const show = (next: Opened | null) => {
    setOpened(next);
    setTyped(BLANK);
    setRefused(null);
    setSaid('');
    setDeciding(false);
    return ++scope.current;
  };
  const open = (space: string, text: string) => {
    const mine = show({ space, text, read: null });
    focusOn('title');
    api.spaceRepositories(space).then(
      read => mine === scope.current && setOpened({ space, text, read }),
      (error: unknown) => mine === scope.current && setRefused({ from: 'list', refusal: refusalOf(error) })
    );
  };
  const leave = (space: string) => {
    if (opened?.space === space) {
      show(null);
    }
  };
  if (!opened) {
    return { open, leave, panel: null, nodeOf };
  }

  const { space, text, read } = opened;
  // One decision at a time; its answer replaces what is shown.
  const decide = (from: Refused['from'], decision: Promise<SpaceRepositories>, done: () => void) => {
    const mine = scope.current;
    setDeciding(true);
    setRefused(null);
    setSaid('');
    decision.then(answer => {
      onChanged();
      if (mine === scope.current) {
        setOpened({ ...opened, read: answer });
        setDeciding(false);
        done();
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        const refusal = refusalOf(error);
        setRefused({ from, refusal });
        setDeciding(false);
        if (from === 'form') {
          focusOn(refusal.reason && refusal.reason in CONSEQUENCES ? 'confirmation' : 'repository');
        } else if (refusal.reason === PARTNERS_LOSE_ACCESS) {
          focusOn('confirmation');
        }
      }
    });
  };
  const attach = (read: string[]) => {
    const repository = typed.repository.trim();
    if (deciding || repository === '') {
      return;
    }
    setConfirmed(read);
    decide('form', api.attachRepository(space, { forge: typed.forge, repository }, read), () => {
      setTyped({ ...typed, repository: '' });
      setSaid(label('ui.admin.spaces.repositories.attached', repository));
      focusOn('repository');
    });
  };
  const detach = (repository: Named, confirmed: string[]) => {
    if (deciding) {
      return;
    }
    setLeaving(repository);
    decide('list', api.detachRepository(space, repository, confirmed), () => {
      setSaid(label('ui.admin.spaces.repositories.detached', repository.repository));
      focusOn('title');
    });
  };
  // What was refused is about what was typed: another text asks again.
  const write = (change: Partial<typeof BLANK>) => {
    setTyped({ ...typed, ...change });
    setRefused(null);
    setSaid('');
  };
  const refusalFrom = (from: Refused['from']) => (refused?.from === from ? refused.refusal : null);
  const listRefusal = refusalFrom('list');
  const lost = listRefusal?.reason === PARTNERS_LOSE_ACCESS ? listRefusal : null;
  const formRefusal = refusalFrom('form');
  const consequence = CONSEQUENCES[formRefusal?.reason ?? ''];
  const owners = String(formRefusal?.parameters?.[0] ?? '');
  return {
    open,
    leave,
    nodeOf,
    panel: {
      space,
      title: label('ui.admin.spaces.repositories.title', text),
      rows: read && read.repositories.map(({ forge, repository, configured }) => ({
        key: keyOf({ forge, repository }),
        repository,
        configured: configured ? label('ui.admin.spaces.repositories.configured') : null,
        detach: configured ? null : () => detach({ forge, repository }, []),
        node: nodeOf(`detach:${keyOf({ forge, repository })}`)
      })),
      empty: read?.repositories.length === 0 ? label('ui.admin.spaces.repositories.none') : null,
      orphans: read?.repositories.some(({ configured }) => !configured) ? label('ui.admin.spaces.repositories.orphans') : null,
      refusal: listRefusal && !lost ? refusalText(labels, listRefusal) : null,
      detachment: lost && {
        asked: refusalText(labels, lost),
        consequence: label('ui.admin.spaces.repositories.detach.lost', leaving.repository),
        go: label('ui.admin.spaces.repositories.detach.confirm'),
        confirm: () => detach(leaving, (lost.parameters ?? []).slice(1).map(String)),
        cancel: () => {
          setRefused(null);
          focusOn(`detach:${keyOf(leaving)}`);
        }
      },
      said,
      form: {
        ...typed,
        forges: FORGES.map(value => ({ value, name: label(`ui.setup.forge.${value}`) })),
        chooseForge: forge => write({ forge }),
        type: repository => write({ repository }),
        ready: typed.repository.trim() !== '',
        attach: event => {
          event.preventDefault();
          attach([]);
        },
        refusal: formRefusal && !consequence ? refusalText(labels, formRefusal) : null,
        confirmation: formRefusal && consequence ? {
          asked: refusalText(labels, formRefusal),
          consequence: label(consequence, typed.repository.trim(), owners, space),
          go: label('ui.admin.spaces.repositories.confirm'),
          confirm: () => attach([...new Set([...confirmed, ...owners.split(', ')])]),
          cancel: () => {
            setRefused(null);
            focusOn('repository');
          }
        } : null
      },
      journal: (read?.decisions ?? []).map((decision, index, all) => ({
        key: String(all.length - index),
        what: label(`ui.admin.spaces.repositories.journal.${decision.attached ? 'attached' : 'detached'}`, decision.repository),
        trace: label('ui.admin.spaces.journal.trace', decision.person, dayAndTime(decision.at)?.[0] ?? decision.at)
      })),
      close: () => {
        show(null);
        focusOn(`open:${space}`);
      }
    }
  };
}
