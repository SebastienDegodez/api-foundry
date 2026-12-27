// The ViewModel of « À valider » (A4.6), beside the catalogue: the claims of the other teams, the oldest first, each with the button that
// validates it, or what keeps the person from it, as Foundry says it. Nothing is shown while no claim waits, and when they cannot be read:
// the catalogue does not depend on them. A claim refused to the person is told under the list, read again, since someone may have been faster.
import { useEffect, useRef, useState } from 'react';
import type { OtherTeamClaim, OtherTeamClaims } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { ClaimsToValidateGateway } from '../../application/ClaimsToValidateGateway';

export type ClaimsToValidateViewModelInput = {
  api: ClaimsToValidateGateway;
  labels: Labels;
  // An API received an owner: the catalogue shown beside has changed.
  onValidated: () => void;
};

export type ClaimsToValidateViewModel = {
  label: Label;
  // Null until read, and when there is nothing to tell.
  card: {
    titleNode: FocusNode;
    // « obstacle » in place of the button when the person does not validate this one.
    rows: { id: string; api: string; asked: string; obstacle: string | null; validateLabel: string; validate: () => void }[];
    busy: boolean;
    // What the last validation did, empty before one.
    said: string;
    refusal: string | null;
  } | null;
};

export function useClaimsToValidateViewModel({ api, labels, onValidated }: ClaimsToValidateViewModelInput): ClaimsToValidateViewModel {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const { nodeOf, focusOn } = useFocus();
  const [claims, setClaims] = useState<OtherTeamClaim[]>([]);
  const [busy, setBusy] = useState(false);
  const [validated, setValidated] = useState<OtherTeamClaim | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // What was asked through one gateway: another one, or the end of the page, drops the answer.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    api.otherTeamClaims().then(read => mine === scope.current && setClaims(read.claims), () => undefined);
    return () => {
      scope.current++;
    };
  }, [api]);

  const validate = (claim: OtherTeamClaim) => {
    const mine = scope.current;
    // The button pressed is gone or disabled: the title gets the focus.
    const answered = (read: OtherTeamClaims | null, why: Refusal | null) => {
      if (mine !== scope.current) {
        return;
      }
      setClaims(before => read?.claims ?? before);
      setValidated(why ? null : claim);
      setRefusal(why);
      setBusy(false);
      focusOn('title');
    };
    setBusy(true);
    setValidated(null);
    setRefusal(null);
    api.validateOtherTeamClaim(claim.id).then(left => {
      answered(left, null);
      onValidated();
    }, async (error: unknown) => answered(await api.otherTeamClaims().catch(() => null), refusalOf(error)));
  };

  return {
    label,
    card: claims.length > 0 || validated || refusal ? {
      titleNode: nodeOf('title'),
      rows: claims.map(claim => ({
        id: claim.id,
        api: claim.api,
        asked: label('ui.toValidate.asked', claim.space, dayAndTime(claim.at)?.[0] ?? claim.at),
        obstacle: claim.obstacle && label(`ui.refusal.${claim.obstacle}`),
        validateLabel: label('ui.admin.claims.validateFor', claim.api, claim.space),
        validate: () => validate(claim)
      })),
      busy,
      said: validated ? label('ui.admin.apis.said.assigned', validated.api, validated.space) : '',
      refusal: refusal && refusalText(labels, refusal)
    } : null
  };
}
