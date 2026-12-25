// The revocation of a personal token (A6.4), alike on the three pages that list tokens: its button opens the window that says what the
// revocation stops, Foundry revokes, then the page reads its list again. A refusal is written in the window. The focus goes back to the
// button when the person gives up, to the title of the list once the token is revoked, whose button is gone.
import { useEffect, useRef, useState } from 'react';
import type { TokenRow } from '../application/personalTokens';
import type { ConfirmationViewModel } from '../ConfirmationWindow/ConfirmationWindow';
import { refusalOf, refusalText, type Label, type Labels, type Refusal } from '../kernel/labels';
import { useFocus, type FocusNode } from '../useFocus/useFocus';

export type TokenRevocationInput = {
  label: Label;
  labels: Labels;
  // What the list is read with: another one closes the window and drops the answers of the former.
  source: unknown;
  revoke: (id: string) => Promise<void>;
  onRevoked: () => void;
};

export type TokenRevocation = {
  titleNode: FocusNode;
  buttonNode: (id: string) => FocusNode;
  ask: (row: TokenRow) => void;
  // What a screen reader hears once a token is revoked; empty before.
  said: string;
  confirmation: ConfirmationViewModel | null;
};

const TITLE = 'title';
const buttonOf = (id: string) => `token ${id}`;

export function useTokenRevocation({ label, labels, source, revoke, onRevoked }: TokenRevocationInput): TokenRevocation {
  const { nodeOf, focusOn } = useFocus();
  const [open, setOpen] = useState<TokenRow | null>(null);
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

  const confirm = ({ id, name }: TokenRow) => {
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
        setRefusal(refusalOf(error));
        setDeciding(false);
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
    said: revoked === null ? '' : label('ui.tokens.revoke.done', revoked),
    confirmation: open && {
      title: open.revoke ?? '',
      loss: label('ui.tokens.revoke.loss'),
      consequence: label('ui.tokens.revoke.consequence'),
      cancelLabel: label('ui.tokens.revoke.cancel'),
      deciding,
      refusal: refusal && refusalText(labels, refusal),
      confirm: () => confirm(open),
      cancel: () => {
        setOpen(null);
        focusOn(buttonOf(open.id));
      }
    }
  };
}
