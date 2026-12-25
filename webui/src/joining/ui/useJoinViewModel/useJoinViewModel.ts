// The ViewModel of the page « Rejoindre un espace » (A2.10): the spaces the person may ask to join, with where their last request
// for each stands. A person of no space reads it in place of the screens of a team. Whether an answer came is asked again on demand;
// once accepted, the page is told, and shows the space. A refusal is written under the list.
import { useCallback, useEffect, useRef, useState } from 'react';
import type { JoinableSpaces } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { joinableRows, someWaiting, type JoinableRow } from '../../application/joining';
import type { JoiningGateway } from '../../application/JoiningGateway';

export type JoinViewModelInput = {
  api: JoiningGateway;
  labels: Labels;
  // The person has a role in no team space.
  outside: boolean;
  // They may have been given a role: the rest of the page reads their spaces again.
  onAnswered: () => void;
};

export type JoinViewModel = {
  label: Label;
  title: string;
  intro: string;
  // The address the requests carry, once read; null when it is not verified.
  address: string | null;
  unverified: boolean;
  // Null until read, and when the address is not verified.
  list: {
    rows: (JoinableRow & { act: () => void })[];
    // Something is on its way: nothing else is sent until it is answered.
    busy: boolean;
    // Asks whether an answer came; null when none is awaited.
    check: (() => void) | null;
  } | null;
  // What the last action did, empty before one.
  said: string;
  refusal: string | null;
};

export function useJoinViewModel({ api, labels, outside, onAnswered }: JoinViewModelInput): JoinViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [read, setRead] = useState<JoinableSpaces | null>(null);
  const [busy, setBusy] = useState(false);
  const [said, setSaid] = useState<{ key: string; space?: string } | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The answers asked with one gateway: another one, or the end of the page, drops them.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setRead(null);
    setBusy(false);
    api.joinableSpaces().then(spaces => mine === scope.current && setRead(spaces), (error: unknown) => mine === scope.current && setRefusal(refusalOf(error)));
    return () => {
      scope.current++;
    };
  }, [api]);

  // Shows the spaces as Foundry answers them. A refusal may say that they changed meanwhile: they are read again.
  const send = (request: Promise<JoinableSpaces>, done: (spaces: JoinableSpaces) => { key: string; space?: string }) => {
    const mine = scope.current;
    const current = () => mine === scope.current;
    setBusy(true);
    setRefusal(null);
    setSaid(null);
    request.then(spaces => {
      if (current()) {
        setRead(spaces);
        setSaid(done(spaces));
        setBusy(false);
      }
    }, (error: unknown) => {
      if (current()) {
        setRefusal(refusalOf(error));
        api.joinableSpaces().then(spaces => current() && setRead(spaces), () => undefined).finally(() => current() && setBusy(false));
      }
    });
  };

  const actOn = ({ space, text, waiting }: JoinableRow) => () => waiting
    ? send(api.withdrawJoinRequest(waiting), () => ({ key: 'ui.join.withdrawn', space: text }))
    : send(api.askToJoin(space), () => ({ key: 'ui.join.asked', space: text }));

  const check = () => {
    onAnswered();
    send(api.joinableSpaces(), spaces => ({ key: someWaiting(spaces) ? 'ui.join.stillWaiting' : 'ui.join.answered' }));
  };

  const verified = read !== null && read.address !== null;
  return {
    label,
    title: label(outside ? 'ui.join.none' : 'ui.join.title'),
    intro: label(outside ? 'ui.join.none.intro' : 'ui.join.intro'),
    address: read?.address ? label('ui.join.address', read.address) : null,
    unverified: read !== null && !verified,
    list: verified ? {
      rows: joinableRows(label, read).map(row => ({ ...row, act: actOn(row) })),
      busy,
      check: someWaiting(read) ? check : null
    } : null,
    said: said ? label(said.key, said.space) : '',
    refusal: refusal && refusalText(labels, refusal)
  };
}
