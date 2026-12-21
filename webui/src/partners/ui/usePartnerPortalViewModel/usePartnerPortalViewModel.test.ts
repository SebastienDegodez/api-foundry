import { renderHook } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { usePartnerPortalViewModel } from './usePartnerPortalViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.partnerPortal.intro': 'Vous voyez seulement les API ouvertes à {0}.', 'ui.partnerPortal.apis': 'API ouvertes à {0}',
  'ui.partnerPortal.empty': 'Aucune API n\'est encore ouverte à {0}.', 'ui.partnerPortal.version': 'version {0}', 'ui.partnerPortal.verified': 'vérifiée le {0}'
};

describe('usePartnerPortalViewModel', () => {
  it('lists the APIs open to the company, each linked to its page', () => {
    const catalogue = { company: 'lumen-bank', name: 'Lumen Bank', apis: [{ name: 'acme payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z' }] };
    const { result, unmount } = renderHook(() => usePartnerPortalViewModel({ catalogue, labels }));
    expect(result.current).toMatchObject({
      intro: 'Vous voyez seulement les API ouvertes à Lumen Bank.', heading: 'API ouvertes à Lumen Bank', empty: null,
      apis: [{ name: 'acme payments', version: 'version 2.3.0', verified: 'vérifiée le 2026-12-10', href: '#partners/acme%20payments' }]
    });
    unmount();
  });

  it('says when no API is open to the company yet', () => {
    const { result, unmount } = renderHook(() => usePartnerPortalViewModel({ catalogue: { company: 'lumen-bank', name: 'Lumen Bank', apis: [] }, labels }));
    expect([result.current.apis, result.current.empty]).toEqual([[], 'Aucune API n\'est encore ouverte à Lumen Bank.']);
    unmount();
  });
});
