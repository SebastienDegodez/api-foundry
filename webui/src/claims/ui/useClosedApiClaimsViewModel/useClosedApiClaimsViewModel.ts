// The ViewModel of the claims on an API that closed with an archived team space of the person (A2.2), on the page of the API: a member of that
// space no longer works in it, and still reads here what became of its claim. Nothing is shown when none did, or when Foundry cannot tell.
import { useEffect, useState } from 'react';
import type { ClosedApiClaim } from '../../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import type { ClosedClaimsGateway } from '../../application/ClaimsGateway';

export type ClosedApiClaimsViewModelInput = { api: ClosedClaimsGateway; name: string; labels: Labels };

export type ClosedApiClaimsViewModel = { state: string; rows: { space: string; text: string }[] };

export function useClosedApiClaimsViewModel({ api, name, labels }: ClosedApiClaimsViewModelInput): ClosedApiClaimsViewModel {
  const [read, setRead] = useState<ClosedApiClaim[]>([]);
  useEffect(() => {
    let current = true;
    setRead([]);
    api.closedApiClaims(name).then(({ claims }) => current && setRead(claims), () => undefined);
    return () => {
      current = false;
    };
  }, [api, name]);
  return {
    state: labelOf(labels, 'ui.claim.closed.archived'),
    rows: read.map(({ space, person, at }) => ({ space, text: labelOf(labels, 'ui.claim.closed.archived.for', space, person, dayAndTime(at)?.[0] ?? at) }))
  };
}
