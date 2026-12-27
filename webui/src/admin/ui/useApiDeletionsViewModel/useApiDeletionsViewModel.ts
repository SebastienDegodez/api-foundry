// The ViewModel of the deleted APIs in the Administration (A2.9): the API to delete, what the person reads before they confirm, always, and
// the list of those deleted, each restored at once since its line names the partners who will see it again. When a partner came meanwhile,
// Foundry refuses: the names are read again, then asked about or shown on the line.
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import type { ApiDeletions, ApiReader, DeletedApi } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { SpaceChoice } from '../../../shared/kernel/spaces';
import { dayAndTime } from '../../../shared/kernel/written';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';

export type ApiDeletionsViewModelInput = {
  api: Pick<AdminGateway, 'apiDeletions' | 'deleteApi' | 'restoreApi'>;
  labels: Labels;
  // The team spaces Foundry knows, as they are written; null for a person who does not administer the instance.
  spaces: SpaceChoice[] | null;
  // An API was deleted or restored: the claims and the assignments shown beside have changed.
  onDecided: () => void;
};

// The partners who lose the API and what becomes of its mock, then of everything else.
export type DeletionConfirmation = { asked: string; consequences: string[]; go: string; confirm: () => void; cancel: () => void };

export type ApiDeletionsPanel = {
  label: Label;
  nodeOf: (...keys: string[]) => FocusNode;
  // Null while Foundry answers, or when it cannot.
  form: { api: string; apis: { value: string; text: string }[]; choose: (api: string) => void; ready: boolean; submit: (event: FormEvent) => void } | null;
  confirmation: DeletionConfirmation | null;
  deleted: { api: string; what: string; trace: string; back: string; restoreLabel: string; restore: () => void }[];
  // Said once read, when none is deleted.
  empty: string | null;
  journal: { key: string; what: string; trace: string }[];
  deciding: boolean;
  // What the last answer did, empty before one.
  said: string;
  refusal: string | null;
};

export type ApiDeletionsViewModel = {
  // Null for a person who does not administer the instance.
  panel: ApiDeletionsPanel | null;
  // Reads the deletions again: another zone changed who owns an API, and so who reads it.
  reload: () => void;
};

const ASKS_AGAIN = 'DeletedApiReadByPartners';
const slugs = (partners: ApiReader[]) => partners.map(({ company }) => company);
const names = (partners: ApiReader[]) => partners.map(({ name }) => name).join(', ');

export function useApiDeletionsViewModel({ api, labels, spaces, onDecided }: ApiDeletionsViewModelInput): ApiDeletionsViewModel {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const administers = spaces !== null;
  const [read, setRead] = useState<ApiDeletions | null>(null);
  const [chosen, setChosen] = useState('');
  const [asked, setAsked] = useState(false);
  const [deciding, setDeciding] = useState(false);
  const [said, setSaid] = useState<{ key: string; api: string } | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const { nodeOf, focusOn } = useFocus();
  // The last reading or decision asked for: the answer of an older one is not shown.
  const scope = useRef(0);

  // Answers what it read; null when it could not, or when a later one was asked for.
  const reload = useCallback(async (): Promise<ApiDeletions | null> => {
    const mine = ++scope.current;
    setDeciding(false);
    setAsked(false);
    setSaid(null);
    try {
      const answer = await api.apiDeletions();
      if (mine !== scope.current) {
        return null;
      }
      setRead(answer);
      setRefusal(null);
      return answer;
    } catch (error) {
      if (mine === scope.current) {
        setRead(null);
        setRefusal(refusalOf(error));
      }
      return null;
    }
  }, [api]);
  useEffect(() => {
    if (!administers) {
      return;
    }
    void reload();
    return () => {
      scope.current++;
    };
  }, [administers, reload]);
  const again = () => {
    if (administers) {
      void reload();
    }
  };
  if (!spaces) {
    return { panel: null, reload: again };
  }

  const refused = async (name: string, why: Refusal) => {
    const answer = await reload();
    if (!answer) {
      return;
    }
    if (why.reason === ASKS_AGAIN && answer.apis.some(one => one.api === name)) {
      setAsked(true);
      focusOn('confirmation');
      return;
    }
    setRefusal(why);
    focusOn('title');
  };
  // One decision at a time; its answer replaces what is shown.
  const decide = (name: string, keyFor: (answer: ApiDeletions) => string, decision: () => Promise<ApiDeletions>) => {
    if (deciding) {
      return;
    }
    const mine = ++scope.current;
    setDeciding(true);
    setRefusal(null);
    setSaid(null);
    decision().then(answer => {
      onDecided();
      if (mine === scope.current) {
        setRead(answer);
        setAsked(false);
        setChosen('');
        setSaid({ key: keyFor(answer), api: name });
        setDeciding(false);
        focusOn('title');
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        void refused(name, refusalOf(error));
      }
    });
  };

  const apis = read?.apis ?? [];
  const picked = apis.find(one => one.api === chosen);
  const written = (space: string) => spaces.find(({ id }) => id === space)?.text ?? space;
  const day = (at: string) => dayAndTime(at)?.[0] ?? at;
  const lost = (partners: ApiReader[]) =>
    partners.length === 0 ? [label('ui.admin.deletions.confirm.closed')] : partners.map(({ name }) => label('ui.admin.deletions.confirm.lost', name));
  // An API Microcks holds no more is no longer deleted, but is not in the catalogue either.
  const restoredIn = (name: string) => ({ apis: known }: ApiDeletions) =>
    known.some(one => one.api === name) ? 'ui.admin.deletions.said.restored' : 'ui.admin.deletions.said.restoredGone';
  const rowOf = (one: DeletedApi) => ({
    api: one.api,
    what: label('ui.admin.deletions.what', one.api, one.version ?? label('ui.admin.deletions.gone')),
    trace: [...one.teams.map(written), label('ui.admin.deletions.trace', one.person, day(one.at))].join(' · '),
    back: one.partners.length === 0 ? label('ui.admin.deletions.back.none')
      : label(one.version === null ? 'ui.admin.deletions.back.onceImported' : 'ui.admin.deletions.back', names(one.partners)),
    restoreLabel: label('ui.admin.deletions.restoreFor', one.api),
    restore: () => decide(one.api, restoredIn(one.api), () => api.restoreApi(one.api, slugs(one.partners)))
  });
  return {
    reload: again,
    panel: {
      label,
      nodeOf,
      form: read ? {
        api: picked?.api ?? '',
        apis: apis.map(one => ({ value: one.api, text: label('ui.admin.deletions.option', one.api, one.version) })),
        // What was asked or refused is about what was chosen: another choice asks again.
        choose: name => {
          setChosen(name);
          setAsked(false);
          setRefusal(null);
          setSaid(null);
        },
        ready: Boolean(picked) && !deciding,
        submit: event => {
          event.preventDefault();
          if (picked && !deciding) {
            setRefusal(null);
            setSaid(null);
            setAsked(true);
            focusOn('confirmation');
          }
        }
      } : null,
      confirmation: asked && picked ? {
        asked: [...lost(picked.partners), label('ui.admin.deletions.confirm.mock')].join(' '),
        consequences: [label('ui.admin.deletions.confirm.consequence', picked.api), label('ui.admin.deletions.confirm.sdk')],
        go: label('ui.admin.deletions.confirm.go', picked.api),
        confirm: () => decide(picked.api, () => 'ui.admin.deletions.said.deleted', () => api.deleteApi(picked.api, slugs(picked.partners))),
        cancel: () => {
          setAsked(false);
          focusOn('api');
        }
      } : null,
      deleted: (read?.deleted ?? []).map(rowOf),
      empty: read?.deleted.length === 0 ? label('ui.admin.deletions.none') : null,
      journal: (read?.decisions ?? []).map((decision, index, all) => ({
        key: String(all.length - index),
        what: label(`ui.admin.deletions.journal.${decision.deleted ? 'deleted' : 'restored'}`, decision.api),
        trace: label('ui.admin.spaces.journal.trace', decision.person, day(decision.at))
      })),
      deciding,
      said: said ? label(said.key, said.api) : '',
      refusal: refusal && refusalText(labels, refusal)
    }
  };
}
