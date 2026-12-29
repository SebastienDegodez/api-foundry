// The revocation of a personal token (A6.4) or the end of an agent (A6.10), alike on every page that lists them: its button opens the window that says what the
// revocation stops, Foundry revokes, then the page reads its list again. A refusal is written in the window. The focus goes back to the
// button when the person gives up, to the title of the list once the token is revoked, whose button is gone.
import { useEffect, useRef, useState } from 'react';
import type { ConfirmationViewModel } from '../ConfirmationWindow/ConfirmationWindow';
import { refusalOf, refusalText, type Label, type Labels, type Refusal } from '../kernel/labels';
import { useFocus, type FocusNode } from '../useFocus/useFocus';

// What a button ends: its name, and what the button and the title of the window say; null when there is nothing to end.
export type RevocableRow = { id: string; name: string; revoke: string | null };

export type TokenRevocationInput = {
  // The labels of the window: « ui.tokens.revoke » by default.
  texts?: string;
  label: Label;
  labels: Labels;
  // What the list is read with: another one closes the window and drops the answers of the former.
  source: unknown;
  revoke: (id: string) => Promise<void>;
  onRevoked: () => void;
  // Told of a refusal, which the window also writes: what is listed may have changed.
  onRefused?: (refusal: Refusal) => void;
};

export type TokenRevocation = {
  titleNode: FocusNode;
  buttonNode: (id: string) => FocusNode;
  ask: (row: RevocableRow) => void;
  // What a screen reader hears once a token is revoked; empty before.
  said: string;
  // Something else is said on the page: this is no longer.
  hush: () => void;
  confirmation: ConfirmationViewModel | null;
};

const TITLE = 'title';
const buttonOf = (id: string) => `token ${id}`;

export function useTokenRevocation({ texts = 'ui.tokens.revoke', label, labels, source, revoke, onRevoked, onRefused }: TokenRevocationInput): TokenRevocation {
  const { nodeOf, focusOn } = useFocus();
  const [open, setOpen] = useState<RevocableRow | null>(null);
  const [deciding, setDeciding] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const [revoked, setRevoked] = useState<string | null>(null);
  const scope = useRef(0);

  useEffect(() => {
    scope.current++;
    setOpen(null);
    setRevoked(null);
    return () => {
      scope.current++;
    };
  }, [source]);

  const confirm = ({ id, name }: RevocableRow) => {
    if (deciding) {
      return;
    }
    const mine = scope.current;
    setDeciding(true);
    setRefusal(null);
    revoke(id).then(() => {
      if (mine === scope.current) {
        setOpen(null);
        setRevoked(name);
        focusOn(TITLE);
        onRevoked();
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        const refused = refusalOf(error);
        setRefusal(refused);
        setDeciding(false);
        onRefused?.(refused);
      }
    });
  };

  return {
    titleNode: nodeOf(TITLE),
    buttonNode: id => nodeOf(buttonOf(id)),
    ask: row => {
      setOpen(row);
      setDeciding(false);
      setRefusal(null);
      setRevoked(null);
    },
    hush: () => setRevoked(null),
    said: revoked === null ? '' : label(`${texts}.done`, revoked),
    confirmation: open && {
      title: open.revoke ?? '',
      loss: label(`${texts}.loss`),
      consequence: label(`${texts}.consequence`),
      cancelLabel: label(`${texts}.cancel`),
      deciding,
      refusal: refusal && refusalText(labels, refusal),
      confirm: () => confirm(open),
      cancel: () => {
        setOpen(null);
        focusOn(buttonOf(open.id), TITLE);
      }
    }
  };
}
