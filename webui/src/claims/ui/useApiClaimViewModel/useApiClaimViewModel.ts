// The ViewModel of the claim of an API by the team space of the person (A4.4, A4.9), on its page: without owner, the button that claims it, or
// who may; how the last claim stands, with its withdrawal while it waits; with an owner, how the claim ended, when there is one to tell. Its
// reading may fail: nothing is then shown of an API with an owner, and why, of one without. A refusal is written under the button, the claim
// read again, since a colleague or an administrator may have been faster.
import { useEffect, useRef, useState } from 'react';
import type { ApiClaimStanding } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import { claimText, type ClaimText } from '../../application/claims';
import type { ClaimsGateway } from '../../application/ClaimsGateway';

export type ApiClaimViewModelInput = {
  api: ClaimsGateway;
  // The name of the API whose page is open, and whether no team owns it.
  name: string;
  ownerless: boolean;
  labels: Labels;
  // The team space the person works in, as it is written.
  teamSpace: string;
};

export type ApiClaimViewModel = {
  label: Label;
  // Null until read, and when there is nothing to tell.
  card: {
    titleNode: FocusNode;
    claim: ClaimText | null;
    // What claiming does, or who may claim, when the person may not.
    hint: string | null;
    // « Revendiquer », or « Retirer la revendication » while it waits; none for who may do neither.
    action: { text: string; primary: boolean; act: () => void; node: FocusNode } | null;
    busy: boolean;
    // What the last action did, empty before one.
    said: string;
    refusal: string | null;
  } | null;
};

export function useApiClaimViewModel({ api, name, ownerless, labels, teamSpace }: ApiClaimViewModelInput): ApiClaimViewModel {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const { nodeOf, focusOn } = useFocus();
  const [read, setRead] = useState<ApiClaimStanding | null>(null);
  const [busy, setBusy] = useState(false);
  const [withdrawn, setWithdrawn] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // What was asked about one API through one gateway: another one, or the end of the page, drops the answer.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setRead(null);
    setBusy(false);
    setWithdrawn(false);
    setRefusal(null);
    api.apiClaim(name).then(standing => mine === scope.current && setRead(standing), (error: unknown) => mine === scope.current && setRefusal(refusalOf(error)));
    return () => {
      scope.current++;
    };
  }, [api, name]);

  // The button pressed is disabled meanwhile: the one that replaces it gets the focus, or the title when there is none.
  const send = (request: Promise<ApiClaimStanding>, takesBack: boolean) => {
    const mine = scope.current;
    const answered = (standing: ApiClaimStanding | null, why: Refusal | null) => {
      if (mine !== scope.current) {
        return;
      }
      setRead(before => standing ?? before);
      setRefusal(why);
      setWithdrawn(takesBack && !why);
      setBusy(false);
      focusOn('action', 'title');
    };
    setBusy(true);
    setRefusal(null);
    setWithdrawn(false);
    request.then(standing => answered(standing, null), async (error: unknown) => answered(await api.apiClaim(name).catch(() => null), refusalOf(error)));
  };

  const claim = read?.claim ?? null;
  const waits = claim?.outcome === 'waiting';
  const actionOf = () => {
    if (claim && read?.withdrawable) {
      return { text: label('ui.claim.withdraw'), primary: false, act: () => send(api.withdrawApiClaim(claim.id, name), true), node: nodeOf('action') };
    }
    return read?.claimable ? { text: label('ui.claim.action'), primary: true, act: () => send(api.claimApi(name), false), node: nodeOf('action') } : null;
  };
  const hintOf = () => {
    if (!read || !ownerless || waits) {
      return null;
    }
    if (read.claimable) {
      return label('ui.claim.intro', teamSpace);
    }
    // Refused, validated or closed: the API has just received an owner, or the refusal says why; who may claim it would mislead.
    return refusal || (claim && claim.outcome !== 'refused') ? null : label('ui.claim.notYou', teamSpace);
  };
  const shown = ownerless ? read || refusal : claim;
  return {
    label,
    card: shown ? {
      titleNode: nodeOf('title'),
      claim: claim && claimText(label, name, claim),
      hint: hintOf(),
      action: actionOf(),
      busy,
      said: withdrawn ? label('ui.claim.said.withdrawn') : '',
      refusal: refusal && refusalText(labels, refusal)
    } : null
  };
}
