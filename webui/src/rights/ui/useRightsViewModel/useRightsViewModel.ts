// The ViewModel of the « Droits » screen (A2.2, A2.3): the team space chosen, who has a role there and who gave it, the
// form that gives a role to a group or to a person by their address, what each role allows and the journal of the decisions.
// Every member of the space reads it; its administrators and those of the instance change it, the others read which right is missing. A decision is saved as soon
// as it is made and counts from the next request on; Foundry decides, a refusal is written under the form.
import { useCallback, useEffect, useEffectEvent, useMemo, useRef, useState, type FormEvent } from 'react';
import type { SpaceRole, SpaceRoles, TeamSpaces } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { spaceChoices, type SpaceChoice } from '../../../shared/kernel/spaces';
import { useIssuedTokens, type IssuedTokensViewModel } from '../../../shared/useIssuedTokens/useIssuedTokens';
import { useApiRightsViewModel, type ApiRightsCard } from '../useApiRightsViewModel/useApiRightsViewModel';
import { useJoinRequestsViewModel, type JoinRequestsCard } from '../useJoinRequestsViewModel/useJoinRequestsViewModel';
import type { RightsGateway } from '../../application/RightsGateway';
import { afterDecision, holderRows, journalLines, permissionRows, ROLES, shownSpace, typedHolder, type HolderRow, type JournalLine, type PermissionRow } from '../../application/rights';

export type RightsViewModelInput = {
  api: RightsGateway;
  labels: Labels;
  // The team space the person works in, shown first when it is one of those they may choose; the space shown then changes
  // only when they choose another, so that a role is never given in a space they are not looking at.
  teamSpace?: string | undefined;
  // A role or a right on an API was given or withdrawn: the rest of the page may show what the person may do.
  onDecided?: (() => void) | undefined;
  // Back to the zone of the Administration that opened the rights of a team space; none when they were opened by themselves.
  onBack?: (() => void) | undefined;
  onRefusal: (refusal: Refusal | null) => void;
};

export type RoleOption = { value: SpaceRole; text: string };

export type RightsViewModel = {
  label: Label;
  back: ((event: { preventDefault: () => void }) => void) | null;
  spaces: { all: SpaceChoice[]; chosen: string; choose: (space: string) => void } | null;
  // The person has a role in no team space, or Foundry knows none yet.
  noSpace: boolean;
  // Why the person changes nothing in the space shown; null when they may, or until its roles are read.
  readOnly: string | null;
  roles: RoleOption[];
  // Who asks to join a space the person administers; none for who administers no space.
  requests: JoinRequestsCard | null;
  // Who has a role in the space, once read.
  holders: {
    rows: (HolderRow & { roleLabel: string; withdrawLabel: string; change: (role: SpaceRole) => void; withdraw: () => void })[];
    empty: string | null;
    // A decision is on its way: none other is taken until it is answered.
    deciding: boolean;
  } | null;
  // None for who only reads the roles.
  form: {
    who: string;
    role: SpaceRole;
    writeWho: (who: string) => void;
    chooseRole: (role: SpaceRole) => void;
    ready: boolean;
    give: (event: FormEvent) => void;
    refusal: string | null;
  } | null;
  // Who has a right on one API of the space, and why.
  onApi: ApiRightsCard | null;
  // The personal tokens created for the space (A6.4), for who administers it.
  tokens: IssuedTokensViewModel | null;
  permissions: PermissionRow[];
  journal: { lines: JournalLine[]; empty: string | null } | null;
};

export function useRightsViewModel({ api, labels, teamSpace = '', onDecided, onBack, onRefusal }: RightsViewModelInput): RightsViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((error: unknown) => onRefusal(error === null ? null : refusalOf(error)));
  const [spaces, setSpaces] = useState<TeamSpaces | null>(null);
  const [chosen, setChosen] = useState('');
  const [read, setRead] = useState<SpaceRoles | null>(null);
  const [who, setWho] = useState('');
  const [role, setRole] = useState<SpaceRole>('reader');
  const [deciding, setDeciding] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The roles of one space: another space, a new API, or the end of the screen, closes them.
  const scope = useRef(0);

  const show = useEffectEvent((all: TeamSpaces) => {
    setSpaces(all);
    setChosen(before => shownSpace(all.spaces, before, teamSpace));
  });

  useEffect(() => {
    let open = true;
    setSpaces(null);
    api.teamSpaces().then(answer => open && show(answer), (error: unknown) => open && reportRefusal(error));
    return () => {
      open = false;
    };
  }, [api]);

  const space = spaces ? chosen : '';
  useEffect(() => {
    const mine = ++scope.current;
    setRead(null);
    setRefusal(null);
    setDeciding(false);
    if (space) {
      // The refusal of the previous space does not stay above this one.
      reportRefusal(null);
      api.spaceRoles(space).then(roles => mine === scope.current && setRead(roles), (error: unknown) => mine === scope.current && reportRefusal(error));
    }
    return () => {
      scope.current++;
    };
  }, [api, space]);

  // Sends a decision and shows the roles as Foundry answers them, then what the person may still do: they may have changed their own role.
  // The role may be that of a person who asked to join: their request no longer waits.
  const decide = (decision: Promise<SpaceRoles>, done?: () => void) => {
    const mine = scope.current;
    setDeciding(true);
    setRefusal(null);
    decision.then(roles => {
      onDecided?.();
      requests.reread();
      return afterDecision(api, space, roles);
    }).then(({ left, roles }) => {
      if (mine === scope.current) {
        if (left) {
          setSpaces(left);
          setChosen(shownSpace(left.spaces, '', teamSpace));
          return;
        }
        setRead(roles);
        setDeciding(false);
        done?.();
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        setRefusal(refusalOf(error));
        setDeciding(false);
      }
    });
  };

  const choices = spaces && spaceChoices(spaces);
  const onApis = useApiRightsViewModel({ api, label, labels, space, roles: read, onDecided });
  // An acceptance gives a role: those of the space shown are read again, and stay when Foundry does not answer.
  const onAccepted = () => {
    const mine = scope.current;
    onDecided?.();
    if (space) {
      api.spaceRoles(space).then(roles => mine === scope.current && setRead(roles), () => undefined);
    }
  };
  const requests = useJoinRequestsViewModel({ api, label, labels, onAccepted });
  const tokensOf = read?.manageable ? read.space : null;
  const readTokens = useMemo(() => (tokensOf === null ? null : () => api.spaceTokens(tokensOf)), [api, tokensOf]);
  const tokens = useIssuedTokens({ label, labels, read: readTokens, revoke: id => api.revokePersonalToken(id) });
  const ready = read !== null && !deciding && who.trim() !== '';
  return {
    label,
    back: onBack ? event => {
      event.preventDefault();
      onBack();
    } : null,
    spaces: choices?.length ? { all: choices, chosen: space, choose: setChosen } : null,
    noSpace: choices?.length === 0,
    readOnly: read && !read.manageable ? label('ui.rights.readOnly', choices?.find(({ id }) => id === space)?.text) : null,
    roles: ROLES.map(value => ({ value, text: label(`ui.rights.role.${value}`) })),
    requests: requests.card,
    holders: read && {
      rows: holderRows(label, read, onApis.given).map(row => ({
        ...row,
        roleLabel: label('ui.rights.roleOf', row.holder.name),
        withdrawLabel: label('ui.rights.withdrawFrom', row.holder.name),
        change: next => decide(api.giveRole(space, row.holder, next)),
        withdraw: () => decide(api.withdrawRole(space, row.holder))
      })),
      empty: read.roles.length === 0 ? label('ui.rights.nobody') : null,
      deciding
    },
    form: read?.manageable === false ? null : {
      who,
      role,
      writeWho: setWho,
      chooseRole: setRole,
      ready,
      give: event => {
        event.preventDefault();
        if (ready) {
          decide(api.giveRole(space, typedHolder(who), role), () => setWho(''));
        }
      },
      refusal: refusal && refusalText(labels, refusal)
    },
    onApi: onApis.card,
    tokens,
    permissions: permissionRows(label),
    journal: read && { lines: journalLines(label, read, onApis.decisions), empty: read.decisions.length + onApis.decisions.length === 0 ? label('ui.rights.journal.none') : null }
  };
}
