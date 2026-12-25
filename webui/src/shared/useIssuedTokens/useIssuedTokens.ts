// The ViewModel of the personal tokens an administrator looks after (A6.4), those of a team space or of the instance: read, then
// revoked one by one. Who may not read them sees nothing of the zone; a storage Foundry cannot read is said in it.
import { useCallback, useEffect, useRef, useState } from 'react';
import { isNotTheirs, issuedTokenRows, type TokenRow } from '../application/personalTokens';
import type { IssuedTokens } from '../kernel/foundry';
import { refusalOf, refusalText, type Label, type Labels, type Refusal } from '../kernel/labels';
import { useTokenRevocation, type TokenRevocation } from '../useTokenRevocation/useTokenRevocation';

export type IssuedTokensInput = {
  label: Label;
  labels: Labels;
  // Reads the tokens; the same function for the same list, null while there is none to read.
  read: (() => Promise<IssuedTokens>) | null;
  revoke: (id: string) => Promise<void>;
};

export type IssuedTokensViewModel = {
  // Null when Foundry cannot read them.
  rows: TokenRow[] | null;
  refusal: string | null;
  revocation: TokenRevocation;
};

export function useIssuedTokens({ label, labels, read, revoke }: IssuedTokensInput): IssuedTokensViewModel | null {
  const [issued, setIssued] = useState<IssuedTokens | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The last reading asked: a former one that answers later is dropped.
  const asked = useRef(0);

  const reload = useCallback(() => {
    const mine = ++asked.current;
    read?.().then(tokens => {
      if (mine === asked.current) {
        setIssued(tokens);
        setRefusal(null);
      }
    }, (error: unknown) => {
      if (mine === asked.current) {
        setIssued(null);
        setRefusal(refusalOf(error));
      }
    });
  }, [read]);

  useEffect(() => {
    setIssued(null);
    setRefusal(null);
    reload();
    return () => {
      asked.current++;
    };
  }, [reload]);

  const revocation = useTokenRevocation({ label, labels, source: read, revoke, onRevoked: reload });
  if (!issued && (!refusal || isNotTheirs(refusal.reason))) {
    return null;
  }
  return { rows: issued && issuedTokenRows(label, issued), refusal: refusal && refusalText(labels, refusal), revocation };
}
