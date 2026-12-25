// The ViewModel of « Demandes pour rejoindre un espace » (A2.11): the requests for every space the person administers, whatever the one the
// screen shows, each with the role to give. An answer counts at once; Foundry decides, and its refusal, such as a request another
// administrator answered meanwhile, is written under the list, read again.
import { useEffect, useRef, useState } from 'react';
import type { JoinRequests, SpaceRole } from '../../../shared/kernel/foundry';
import { refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import { joinRequestRows, type JoinRequestRow } from '../../application/joinRequests';
import type { RightsGateway } from '../../application/RightsGateway';

export type JoinRequestsViewModelInput = {
  api: Pick<RightsGateway, 'joinRequests' | 'acceptJoinRequest' | 'refuseJoinRequest'>;
  label: Label;
  labels: Labels;
  // A role was given: the roles shown beside may have changed.
  onAccepted: () => void;
};

export type JoinRequestsCard = {
  titleNode: FocusNode;
  rows: (JoinRequestRow & { chooseRole: (role: SpaceRole) => void; accept: () => void; refuse: () => void })[];
  // Said once read, when none waits.
  empty: string | null;
  deciding: boolean;
  // What the last answer did, empty before one.
  said: string;
  refusal: string | null;
};

// The card, none for who administers no team space, and how to read the requests again: a role given or withdrawn beside may close one.
export function useJoinRequestsViewModel({ api, label, labels, onAccepted }: JoinRequestsViewModelInput): { card: JoinRequestsCard | null; reread: () => void } {
  const { nodeOf, focusOn } = useFocus();
  const [read, setRead] = useState<JoinRequests | null>(null);
  const [chosen, setChosen] = useState<Record<string, SpaceRole>>({});
  const [deciding, setDeciding] = useState(false);
  const [said, setSaid] = useState<{ key: string; person: string; space: string; role: SpaceRole } | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The answers asked with one gateway: another one, or the end of the screen, drops them.
  const scope = useRef(0);
  // What was last asked: a reading asked before it is out of date.
  const turn = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setRead(null);
    setDeciding(false);
    api.joinRequests().then(requests => mine === scope.current && setRead(requests), (error: unknown) => mine === scope.current && setRefusal(refusalOf(error)));
    return () => {
      scope.current++;
    };
  }, [api]);

  // Without an answer, the requests stay as they were shown.
  const reread = () => {
    const mine = scope.current;
    const asked = ++turn.current;
    api.joinRequests().then(requests => mine === scope.current && asked === turn.current && setRead(requests), () => undefined);
  };

  // The row answered leaves the list: the focus goes to its title, never lost.
  const answer = (decision: Promise<JoinRequests>, key: string, { address, space, role }: JoinRequestRow, done?: () => void) => {
    const mine = scope.current;
    const current = () => mine === scope.current;
    turn.current++;
    setDeciding(true);
    setRefusal(null);
    setSaid(null);
    decision.then(left => {
      done?.();
      if (current()) {
        turn.current++;
        setRead(left);
        setSaid({ key, person: address, space, role });
        setDeciding(false);
        focusOn('title');
      }
    }, (error: unknown) => {
      if (current()) {
        setRefusal(refusalOf(error));
        api.joinRequests().then(left => current() && setRead(left), () => undefined).finally(() => current() && setDeciding(false));
      }
    });
  };

  if (!read?.answerable && !refusal) {
    return { card: null, reread };
  }
  const card: JoinRequestsCard = {
    titleNode: nodeOf('title'),
    rows: joinRequestRows(label, read?.requests ?? [], chosen).map(row => ({
      ...row,
      chooseRole: role => setChosen(before => ({ ...before, [row.id]: role })),
      accept: () => answer(api.acceptJoinRequest(row.id, row.role), 'ui.rights.requests.accepted', row, onAccepted),
      refuse: () => answer(api.refuseJoinRequest(row.id), 'ui.rights.requests.refused', row)
    })),
    empty: read?.requests.length === 0 ? label('ui.rights.requests.none') : null,
    deciding,
    said: said ? saidText(label, said) : '',
    refusal: refusal && refusalText(labels, refusal)
  };
  return { card, reread };
}

const saidText = (label: Label, { key, person, space, role }: { key: string; person: string; space: string; role: SpaceRole }) =>
  key.endsWith('accepted') ? label(key, person, label(`ui.rights.role.${role}`), space) : label(key, person, space);
