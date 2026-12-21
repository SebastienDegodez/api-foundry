import { useEffect, useState } from 'react';
import type { PartnerCatalogue } from '../../shared/kernel/foundry';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';

// Who opened the page (FR-601, principle 7): a person of a partner company, with the view of their company, or a person of
// the company. Standalone, the view of the partner is asked first: Foundry answers it to a partner alone and refuses anyone
// else, who then sees the portal and the workspace as before; any failure counts as a person of the company, whom Foundry
// still checks at each request. Inside a host page and for « #admin » nothing is asked.
export type Audience = { kind: 'reading' } | { kind: 'internal' } | { kind: 'partner'; catalogue: PartnerCatalogue };

// Only the view of a company makes a partner: an answer of another shape counts as a person of the company.
function isPartnerView(answer: unknown): answer is PartnerCatalogue {
  const view = answer as Partial<PartnerCatalogue> | null;
  return typeof view?.company === 'string' && typeof view.name === 'string' && Array.isArray(view.apis);
}

export function usePartnerCatalogue(api: FoundryApi, wanted: boolean): Audience {
  const [audience, setAudience] = useState<{ api: FoundryApi; audience: Audience } | null>(null);
  useEffect(() => {
    if (!wanted) {
      return;
    }
    let current = true;
    api.partnerCatalogue().then(
      catalogue => current && setAudience({ api, audience: isPartnerView(catalogue) ? { kind: 'partner', catalogue } : { kind: 'internal' } }),
      () => current && setAudience({ api, audience: { kind: 'internal' } })
    );
    return () => {
      current = false;
    };
  }, [api, wanted]);
  if (!wanted) {
    return { kind: 'internal' };
  }
  return audience?.api === api ? audience.audience : { kind: 'reading' };
}
