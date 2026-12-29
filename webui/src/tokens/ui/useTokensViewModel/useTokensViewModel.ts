// The ViewModel of the page « Mes jetons » (A6.1, A6.3): the form that creates a token for one team space, the token itself,
// shown once, and the tokens created, each with its last use and its revocation (A6.4). The token lives in this state alone, never in the storage of the browser nor in an
// address: hidden, followed by another one or left with the page, it is gone. A refusal of the creation is written under the
// form; one of the list is shown by the shell.
import { useCallback, useEffect, useEffectEvent, useRef, useState, type FormEvent } from 'react';
import { ownTokenRows, permissionsText, USUAL_PERMISSIONS, type TokenRow } from '../../../shared/application/personalTokens';
import type { PersonalTokens, TokenPermission, TokenPolicy } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { SpaceChoice } from '../../../shared/kernel/spaces';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import { useTokenRevocation, type TokenRevocation } from '../../../shared/useTokenRevocation/useTokenRevocation';
import type { TokensGateway } from '../../application/TokensGateway';
import { durationsUpTo, groupsReadText, longestFor, permissionsFor, tokenDays, tokenSpace, type TokenSpace } from '../../application/tokens';

export type TokensViewModelInput = {
  api: TokensGateway;
  labels: Labels;
  // The team spaces where the person has a role, and the one they work in, chosen first.
  spaces: TokenSpace[];
  teamSpace: string | undefined;
  onRefusal: (refusal: Refusal | null) => void;
  // Writes the token where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

export type TokenForm = {
  titleNode: FocusNode;
  name: string;
  writeName: (name: string) => void;
  spaces: SpaceChoice[];
  space: string;
  chooseSpace: (space: string) => void;
  permissions: { value: TokenPermission; text: string }[];
  permission: TokenPermission;
  permissionHint: string;
  // Why this permission is discouraged; null for the others.
  warning: { title: string; text: string } | null;
  choosePermission: (permission: TokenPermission) => void;
  durations: { value: number; text: string }[];
  days: number;
  durationHint: string;
  chooseDays: (days: number) => void;
  ready: boolean;
  create: (event: FormEvent) => void;
  refusal: string | null;
};

export type CreatedToken = {
  titleNode: FocusNode;
  title: string;
  token: string;
  copy: () => void;
  // What became of the copy, empty before one.
  said: string;
  close: () => void;
};

export type TokensViewModel = {
  label: Label;
  // Whether an administrator closed the personal tokens of the instance (A6.2): none is created, and none serves.
  closed: { titleNode: FocusNode } | null;
  // The permissions left when an administrator withdrew some; null while none is missed.
  limited: string | null;
  // Null for a person with no role in any team space, a token needs one, and while the tokens are closed.
  form: TokenForm | null;
  created: CreatedToken | null;
  // Null until the tokens are read.
  list: { rows: TokenRow[]; groupsRead: string | null; revocation: TokenRevocation } | null;
};

type Shown = { name: string; token: string; copy: 'none' | 'done' | 'failed' };

// What the instance allows until its answer says so: Foundry decides, whatever the form offers.
const UNREAD: TokenPolicy = { open: true, longestDays: 90, permissions: USUAL_PERMISSIONS };
// The refusals that say that the instance allows less than what is shown.
const POLICY_REFUSALS = new Set(['PersonalTokensClosed', 'TokenPermissionNotAllowed', 'TokenDurationRefused']);

const SAID = { none: null, done: 'ui.tokens.copied', failed: 'ui.tokens.copyFailed' };

const clipboard = (text: string) => navigator.clipboard.writeText(text);

export function useTokensViewModel({ api, labels, spaces, teamSpace, onRefusal, copyText = clipboard }: TokensViewModelInput): TokensViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((error: unknown) => onRefusal(refusalOf(error)));
  const { nodeOf, focusOn } = useFocus();
  const [read, setRead] = useState<PersonalTokens | null>(null);
  const [name, setName] = useState('');
  const [chosen, setChosen] = useState('');
  const [wanted, setWanted] = useState<TokenPermission>('reading');
  const [wantedDays, setWantedDays] = useState<number | null>(null);
  const [creating, setCreating] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const [shown, setShown] = useState<Shown | null>(null);
  // The answers asked with one gateway: another one, or the end of the page, drops them.
  const scope = useRef(0);
  // The last reading of the list asked: a former one that answers later is dropped.
  const asked = useRef(0);

  const readAgain = useCallback(() => {
    const mine = ++asked.current;
    api.personalTokens().then(tokens => mine === asked.current && setRead(tokens), (error: unknown) => mine === asked.current && reportRefusal(error));
  }, [api]);

  useEffect(() => {
    scope.current++;
    setRead(null);
    setShown(null);
    setCreating(false);
    readAgain();
    return () => {
      scope.current++;
      asked.current++;
    };
  }, [readAgain]);

  const revocation = useTokenRevocation({
    label,
    labels,
    source: api,
    revoke: id => api.revokePersonalToken(id),
    onRevoked: readAgain
  });

  const policy = read?.policy ?? UNREAD;
  // A token that serves and was created with more than what is allowed now.
  const reduced = read?.tokens.some(token => !token.revoked && !token.expired && !policy.permissions.includes(token.permission)) ?? false;
  const space = tokenSpace(spaces, chosen, teamSpace);
  const permissions = permissionsFor(policy, spaces.find(({ id }) => id === space));
  const permission = permissions.includes(wanted) ? wanted : 'reading';
  const longest = longestFor(permission, policy);
  const days = tokenDays(wantedDays, longest, permission);
  const ready = !creating && name.trim() !== '';

  // The administration is never chosen again by itself: neither for another space nor for the next token.
  const forgetAdministration = () => {
    if (wanted === 'administration') {
      setWanted('reading');
      setWantedDays(null);
    }
  };

  const create = (event: FormEvent) => {
    event.preventDefault();
    if (!ready) {
      return;
    }
    const mine = scope.current;
    const before = asked.current;
    setCreating(true);
    setRefusal(null);
    setShown(null);
    api.createPersonalToken({ name: name.trim(), space, permission, days }).then(({ token, ...answer }) => {
      if (mine === scope.current) {
        setCreating(false);
        setRead(answer);
        if (asked.current === before) {
          // This list is newer than any asked before it.
          asked.current++;
        } else {
          // A token was revoked meanwhile, and neither list may know both.
          readAgain();
        }
        setShown({ name: name.trim(), token, copy: 'none' });
        setName('');
        forgetAdministration();
        focusOn('created');
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        const refused = refusalOf(error);
        setCreating(false);
        setRefusal(refused);
        if (refused.reason === 'PersonalTokensClosed') {
          // The form goes away with the focus it held.
          setRead(now => now && { ...now, policy: { ...now.policy, open: false } });
          focusOn('closed');
        }
        if (POLICY_REFUSALS.has(refused.reason ?? '')) {
          readAgain();
        }
      }
    });
  };

  const copied = (token: string, copy: Shown['copy']) => setShown(now => (now?.token === token ? { ...now, copy } : now));

  return {
    label,
    closed: policy.open ? null : { titleNode: nodeOf('closed') },
    limited: reduced || policy.permissions.length < USUAL_PERMISSIONS.length ? label('ui.tokens.policy.permissions', permissionsText(label, policy.permissions)) : null,
    form: !policy.open || spaces.length === 0 ? null : {
      titleNode: nodeOf('form'),
      name,
      writeName: setName,
      spaces,
      space,
      chooseSpace: id => {
        setChosen(id);
        forgetAdministration();
      },
      permissions: permissions.map(value => ({ value, text: label(`ui.tokens.permission.${value}`) })),
      permission,
      permissionHint: label(`ui.tokens.permission.${permission}.hint`),
      choosePermission: value => {
        if (value === 'administration' || permission === 'administration') {
          // It has its own usual duration: the one chosen for another permission does not make it longer.
          setWantedDays(null);
        }
        setWanted(value);
      },
      warning: permission === 'administration' ? { title: label('ui.tokens.administration.warning'), text: label('ui.tokens.administration.warning.text') } : null,
      durations: durationsUpTo(longest).map(value => ({ value, text: label('ui.tokens.duration.days', value) })),
      days,
      chooseDays: setWantedDays,
      durationHint: label('ui.tokens.duration.hint', longest),
      ready,
      create,
      refusal: refusal && refusalText(labels, refusal)
    },
    created: shown && {
      titleNode: nodeOf('created'),
      title: label('ui.tokens.created', shown.name),
      token: shown.token,
      copy: () => {
        copyText(shown.token).then(() => copied(shown.token, 'done'), () => copied(shown.token, 'failed'));
      },
      said: SAID[shown.copy] ? label(SAID[shown.copy] ?? '') : '',
      close: () => {
        setShown(null);
        focusOn('form');
      }
    },
    list: read && {
      // A space the person is no longer in is written by its identifier.
      rows: ownTokenRows(label, read.tokens, id => spaces.find(choice => choice.id === id)?.text ?? id),
      groupsRead: groupsReadText(label, read),
      revocation
    }
  };
}
