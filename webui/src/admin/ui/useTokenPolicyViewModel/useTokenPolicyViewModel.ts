// The ViewModel of what the instance allows its personal tokens (A6.2), in the Administration: whether they are open, confirmed in a
// window before they are disabled, their longest duration and the permissions allowed, then the journal. Only what the person changed
// is sent: two administrators who decide at once never undo each other. A person who does not administer the instance sees nothing.
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { isNotTheirs, permissionsText, TOKEN_PERMISSIONS } from '../../../shared/application/personalTokens';
import type { ConfirmationViewModel } from '../../../shared/ConfirmationWindow/ConfirmationWindow';
import type { TokenPermission, TokenPolicyChange, TokenPolicyJournal } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';

export type TokenPolicyViewModelInput = { api: Pick<AdminGateway, 'tokenPolicy' | 'changeTokenPolicy'>; labels: Labels };

export type TokenPolicyForm = {
  state: string;
  // « Désactiver les jetons personnels », or « Réactiver… » once they are.
  toggle: { text: string; act: () => void };
  days: string;
  typeDays: (days: string) => void;
  strongest: TokenPermission;
  permissions: { value: TokenPermission; text: string }[];
  chooseStrongest: (permission: TokenPermission) => void;
  // While Foundry answers, the button does nothing more but keeps the focus.
  deciding: boolean;
  ready: boolean;
  save: (event: FormEvent) => void;
  refusal: string | null;
  // Whether the refusal is about the longest duration.
  daysRefused: boolean;
};

export type TokenPolicyViewModel = {
  label: Label;
  nodeOf: (...keys: string[]) => FocusNode;
  // What Foundry did; empty before.
  said: string;
  // Why the policy cannot be read; nothing is decided then.
  refusal: string | null;
  form: TokenPolicyForm | null;
  confirmation: ConfirmationViewModel | null;
  journal: { key: string; what: string; trace: string }[];
};

// What the person changed and has not saved; null for what they left as it is.
type Typed = { days: string | null; strongest: TokenPermission | null };

const UNCHANGED: Typed = { days: null, strongest: null };
const TITLE = 'title';
const TOGGLE = 'toggle';
const WHOLE = /^\d+$/;

export function useTokenPolicyViewModel({ api, labels }: TokenPolicyViewModelInput): TokenPolicyViewModel | null {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const { nodeOf, focusOn } = useFocus();
  const [read, setRead] = useState<TokenPolicyJournal | null>(null);
  const [unread, setUnread] = useState<Refusal | null>(null);
  const [typed, setTyped] = useState(UNCHANGED);
  const [warned, setWarned] = useState(false);
  const [deciding, setDeciding] = useState(false);
  const [refused, setRefused] = useState<Refusal | null>(null);
  const [said, setSaid] = useState('');
  // The last reading or decision asked for: the answer of an older one is dropped.
  const scope = useRef(0);

  const reload = useCallback(() => {
    const mine = ++scope.current;
    api.tokenPolicy().then(answer => {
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

  // One decision; its answer replaces what is shown. Once refused, the policy is read again: another administrator may have decided.
  const decide = (change: TokenPolicyChange, done: () => void) => {
    if (deciding) {
      return;
    }
    const mine = ++scope.current;
    setDeciding(true);
    setRefused(null);
    setSaid('');
    api.changeTokenPolicy(change).then(answer => {
      if (mine === scope.current) {
        setDeciding(false);
        setRead(answer);
        done();
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        setDeciding(false);
        setRefused(refusalOf(error));
        reload();
      }
    });
  };
  const type = (change: Partial<Typed>) => {
    setTyped(now => ({ ...now, ...change }));
    setRefused(null);
    setSaid('');
  };
  const refusal = refused && refusalText(labels, refused);

  const formOf = ({ policy }: TokenPolicyJournal): TokenPolicyForm => {
    const days = typed.days ?? String(policy.longestDays);
    const now = policy.permissions.at(-1) ?? 'reading';
    const strongest = typed.strongest ?? now;
    const readable = WHOLE.test(days);
    const change: TokenPolicyChange = {
      ...(readable && Number(days) !== policy.longestDays ? { longestDays: Number(days) } : {}),
      ...(strongest === now ? {} : { strongestPermission: strongest })
    };
    const ready = readable && Object.keys(change).length > 0;
    return {
      state: label(policy.open ? 'ui.tokens.policy.open' : 'ui.tokens.policy.shut'),
      toggle: policy.open ? {
        text: label('ui.tokens.policy.disable'),
        act: () => {
          // The answer of a decision on its way is waited for first.
          if (!deciding) {
            setWarned(true);
            setRefused(null);
            setSaid('');
          }
        }
      } : {
        text: label('ui.tokens.policy.enable'),
        act: () => decide({ open: true }, () => setSaid(label('ui.tokens.policy.said.enabled')))
      },
      days,
      typeDays: value => type({ days: value }),
      strongest,
      permissions: TOKEN_PERMISSIONS.map((value, index) => ({ value, text: permissionsText(label, TOKEN_PERMISSIONS.slice(0, index + 1)) })),
      chooseStrongest: value => type({ strongest: value }),
      deciding,
      ready,
      save: event => {
        event.preventDefault();
        if (ready) {
          decide(change, () => {
            // What was changed since, while Foundry answered, is not saved: it stays.
            setTyped(now => (now === typed ? UNCHANGED : now));
            setSaid(label('ui.tokens.policy.said.limits'));
            focusOn(TITLE);
          });
        }
      },
      refusal: warned ? null : refusal,
      daysRefused: !warned && refused?.reason === 'TokenDurationRefused'
    };
  };

  return {
    label,
    nodeOf,
    said,
    refusal: unread && refusalText(labels, unread),
    form: read && formOf(read),
    confirmation: warned ? {
      title: label('ui.tokens.policy.disable.title'),
      loss: label('ui.tokens.policy.disable.loss'),
      consequence: label('ui.tokens.policy.disable.consequence'),
      cancelLabel: label('ui.tokens.policy.disable.cancel'),
      deciding,
      refusal,
      confirm: () => decide({ open: false }, () => {
        setWarned(false);
        setSaid(label('ui.tokens.policy.said.disabled'));
        focusOn(TOGGLE);
      }),
      cancel: () => {
        setWarned(false);
        setRefused(null);
        focusOn(TOGGLE, TITLE);
      }
    } : null,
    journal: (read?.decisions ?? []).map(({ person, at, policy }, index, all) => ({
      key: String(all.length - index),
      what: label(policy.open ? 'ui.tokens.policy.journal.open' : 'ui.tokens.policy.journal.shut', policy.longestDays, permissionsText(label, policy.permissions)),
      trace: label('ui.admin.spaces.journal.trace', person, dayAndTime(at)?.[0] ?? at)
    }))
  };
}
