// The ViewModel of the assignments of the APIs in the Administration (A4.1): the APIs without owner, those assigned to a team space,
// the form that assigns one or transfers it, and the journal of these decisions. Before an API open to partner companies changes
// hands, or is left without owner and so taken away from them, the person reads their names and confirms; Foundry asks again when
// one came meanwhile.
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import type { ApiAssignments, AssignableApi } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { SpaceChoice } from '../../../shared/kernel/spaces';
import { dayAndTime } from '../../../shared/kernel/written';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';

export type ApiAssignmentsViewModelInput = {
  api: Pick<AdminGateway, 'apiAssignments' | 'assignApi' | 'withdrawApiAssignment'>;
  labels: Labels;
  // The team spaces Foundry knows, as they are written; null for a person who does not administer the instance.
  spaces: SpaceChoice[] | null;
  // An API was assigned or withdrawn: the claims shown beside may have closed.
  onDecided?: () => void;
};

// The partners an API is open to, and what becomes of it once the person goes on.
export type AssignmentConfirmation = { asked: string; consequence: string; go: string; confirm: () => void; cancel: () => void };

export type ApiAssignmentsPanel = {
  label: Label;
  // Null while Foundry answers, or when it cannot.
  ownerless: { api: string; choose: () => void }[] | null;
  assigned: { api: string; space: string; gone: string | null; transfer: (() => void) | null; withdraw: () => void }[];
  // Why the assignments cannot be read, or one of them withdrawn.
  refusal: string | null;
  // What was just done; empty before.
  said: string;
  withdrawal: AssignmentConfirmation | null;
  form: {
    api: string;
    apis: { value: string; text: string }[];
    chooseApi: (api: string) => void;
    space: string;
    spaces: SpaceChoice[];
    chooseSpace: (space: string) => void;
    // « Affecter », or « Transférer » for an API a space already owns.
    go: string;
    ready: boolean;
    submit: (event: FormEvent) => void;
    refusal: string | null;
    confirmation: AssignmentConfirmation | null;
  };
  journal: { key: string; what: string; trace: string }[];
  nodeOf: (...keys: string[]) => FocusNode;
};

export type ApiAssignmentsViewModel = {
  // Null for a person who does not administer the instance.
  panel: ApiAssignmentsPanel | null;
  // Reads the assignments again: another zone changed who owns an API.
  reload: () => void;
};

const BLANK = { api: '', space: '' };
type From = 'form' | 'list';
// A decision the person is asked to confirm: a withdrawal has no space.
type Asked = { from: From; api: string; space: string };
// The refusals that ask the person to read the partners again.
const ASKS_AGAIN = new Set(['ApiOpenToPartners', 'PartnersLoseAccess']);

export function useApiAssignmentsViewModel({ api, labels, spaces, onDecided }: ApiAssignmentsViewModelInput): ApiAssignmentsViewModel {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const administers = spaces !== null;
  const [read, setRead] = useState<ApiAssignments | null>(null);
  const [chosen, setChosen] = useState(BLANK);
  const [asked, setAsked] = useState<Asked | null>(null);
  const [refused, setRefused] = useState<{ from: From; refusal: Refusal } | null>(null);
  const [said, setSaid] = useState('');
  const [deciding, setDeciding] = useState(false);
  const { nodeOf, focusOn } = useFocus();
  // The last reading or decision asked for: the answer of an older one is not shown.
  const scope = useRef(0);

  // Answers what it read; null when it could not, or when a later one was asked for.
  const reload = useCallback((): Promise<ApiAssignments | null> => {
    const mine = ++scope.current;
    setAsked(null);
    setDeciding(false);
    setSaid('');
    return api.apiAssignments().then(answer => {
      if (mine !== scope.current) {
        return null;
      }
      setRead(answer);
      setRefused(null);
      return answer;
    }, (error: unknown) => {
      if (mine === scope.current) {
        setRead(null);
        setRefused({ from: 'list', refusal: refusalOf(error) });
      }
      return null;
    });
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

  const apis = read?.apis ?? [];
  const named = (name: string) => apis.find(one => one.api === name);
  const written = (space: string) => spaces.find(({ id }) => id === space)?.text ?? space;
  const teams = (one: AssignableApi) => one.teams.map(written).join(', ');
  // Whether what is decided takes the API away from its partners: a withdrawal that leaves it without owner, never an assignment.
  const losesIt = (from: From, name: string) => from === 'list' && Boolean(named(name)?.lostOnceWithdrawn);
  const partnersOf = (name: string) => named(name)?.partners ?? [];

  // What Foundry now answers of the API whose assignment was withdrawn: its repositories may give it to a space, or to none.
  const withdrawnText = (name: string, left: AssignableApi | undefined) => {
    if (left?.ownerless) {
      return label('ui.admin.apis.said.ownerless', name);
    }
    return left && left.teams.length > 0 ? label('ui.admin.apis.said.back', name, teams(left)) : label('ui.admin.apis.said.withdrawn', name);
  };
  // A partner came since the person read the API: the names are read again, then asked about. An API Foundry no longer lists for them is
  // refused as one it does not know.
  const askAgain = async (decision: Asked) => {
    const answer = await reload();
    if (!answer) {
      return;
    }
    if (answer.apis.some(one => one.api === decision.api)) {
      setAsked(decision);
      focusOn('confirmation');
      return;
    }
    const reason = decision.from === 'form' ? 'AssignedApiUnknown' : 'ApiNotAssigned';
    setRefused({ from: decision.from, refusal: { message: reason, reason, parameters: [decision.api] } });
    focusOn(decision.from === 'form' ? 'api' : 'title');
  };
  // One decision at a time; its answer replaces what is shown.
  const decide = ({ from, api: name, space }: Asked) => {
    const mine = ++scope.current;
    // What the person read: a company whose access follows the API, or one that loses it, which Foundry tells apart.
    const read = ({ company }: { company: string }) => (losesIt(from, name) ? `${company}:${name}` : company);
    const confirmed = partnersOf(name).map(read);
    setDeciding(true);
    setRefused(null);
    setSaid('');
    const decision = from === 'form' ? api.assignApi(name, space, confirmed) : api.withdrawApiAssignment(name, confirmed);
    decision.then(answer => {
      onDecided?.();
      if (mine !== scope.current) {
        return;
      }
      const left = answer.apis.find(one => one.api === name);
      setRead(answer);
      setAsked(null);
      setDeciding(false);
      if (from === 'form') {
        setChosen(BLANK);
        setSaid(label(left ? 'ui.admin.apis.said.assigned' : 'ui.admin.apis.said.private', name, written(space)));
      } else {
        setSaid(withdrawnText(name, left));
      }
      focusOn('title');
    }, (error: unknown) => {
      if (mine !== scope.current) {
        return;
      }
      const refusal = refusalOf(error);
      if (ASKS_AGAIN.has(refusal.reason ?? '')) {
        void askAgain({ from, api: name, space });
        return;
      }
      setAsked(null);
      setRefused({ from, refusal });
      setDeciding(false);
      focusOn(from === 'form' ? 'api' : 'title');
    });
  };
  const start = (decision: Asked) => {
    if (deciding) {
      return;
    }
    if (partnersOf(decision.api).length === 0) {
      decide(decision);
      return;
    }
    setRefused(null);
    setSaid('');
    setAsked(decision);
    focusOn('confirmation');
  };
  // What the person reads of the partners: their access follows the API, or ends when the withdrawal leaves it without owner.
  const askedOf = (partners: string[], lost: boolean) => {
    if (partners.length === 0) {
      return label('ui.admin.apis.confirm.closed');
    }
    return lost ? partners.map(name => label('ui.admin.apis.confirm.withdraw.lost', name)).join('. ') : label('ui.refusal.ApiOpenToPartners', partners.join(', '));
  };
  const confirmationFrom = (from: From): AssignmentConfirmation | null => {
    if (asked?.from !== from) {
      return null;
    }
    const lost = losesIt(from, asked.api);
    const key = from === 'form' ? 'assign' : 'withdraw';
    const transferred = from === 'form' && !named(asked.api)?.ownerless;
    return {
      asked: askedOf(partnersOf(asked.api).map(({ name }) => name), lost),
      consequence: label(lost ? 'ui.admin.apis.confirm.withdraw.ownerless' : `ui.admin.apis.confirm.${key}.consequence`, asked.api, written(asked.space)),
      go: label(transferred ? 'ui.admin.apis.confirm.transfer' : `ui.admin.apis.confirm.${key}`),
      confirm: () => {
        if (!deciding) {
          decide(asked);
        }
      },
      cancel: () => {
        setAsked(null);
        focusOn(from === 'form' ? 'api' : `withdraw:${asked.api}`);
      }
    };
  };
  // What was asked or refused is about what was chosen: another choice asks again.
  const choose = (change: Partial<typeof BLANK>) => {
    setChosen({ ...chosen, ...change });
    setAsked(null);
    setRefused(null);
    setSaid('');
  };
  const pick = (name: string) => {
    choose({ api: name });
    focusOn('space');
  };
  const refusalFrom = (from: From) => (refused?.from === from ? refusalText(labels, refused.refusal) : null);
  // Foundry assigns an API its catalogue holds.
  const assignable = apis.filter(({ version }) => version !== null);
  const owner = (one: AssignableApi) => {
    if (one.ownerless) {
      return label('ui.admin.apis.owner.none');
    }
    return teams(one) || label('ui.admin.apis.owner.unknown');
  };
  const picked = assignable.find(one => one.api === chosen.api);
  return {
    reload: again,
    panel: {
      label,
      nodeOf,
      ownerless: read && apis.filter(({ ownerless }) => ownerless).map(({ api: name }) => ({ api: name, choose: () => pick(name) })),
      assigned: apis.flatMap(({ api: name, version, assignedTo }) => (assignedTo ? [{
        api: name,
        space: written(assignedTo),
        gone: version === null ? label('ui.admin.apis.gone') : null,
        transfer: version === null ? null : () => pick(name),
        withdraw: () => start({ from: 'list', api: name, space: assignedTo })
      }] : [])),
      refusal: refusalFrom('list'),
      said,
      withdrawal: confirmationFrom('list'),
      form: {
        api: picked?.api ?? '',
        apis: assignable.map(one => ({ value: one.api, text: label('ui.admin.apis.option', one.api, owner(one)) })),
        chooseApi: name => choose({ api: name }),
        space: chosen.space,
        spaces,
        chooseSpace: space => choose({ space }),
        go: label(picked && !picked.ownerless ? 'ui.admin.apis.transfer' : 'ui.admin.apis.assign'),
        ready: Boolean(picked && chosen.space),
        submit: event => {
          event.preventDefault();
          if (picked && chosen.space) {
            start({ from: 'form', api: picked.api, space: chosen.space });
          }
        },
        refusal: refusalFrom('form'),
        confirmation: confirmationFrom('form')
      },
      journal: (read?.decisions ?? []).map((decision, index, all) => ({
        key: String(all.length - index),
        what: label(`ui.admin.apis.journal.${decision.assigned ? 'assigned' : 'withdrawn'}`, decision.api, decision.space),
        trace: label('ui.admin.spaces.journal.trace', decision.person, dayAndTime(decision.at)?.[0] ?? decision.at)
      }))
    }
  };
}
