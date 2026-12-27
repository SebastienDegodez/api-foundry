import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiPage, ClosedApiClaim } from '../../shared/kernel/foundry';
import { aMigrationGuide, anApiPage, aVersionComparison, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { CatalogueWithChanges } from './CatalogueWithChanges';

const labels = {
  'ui.tab.changes': 'Changements',
  'ui.changes.versions': '{0} → {1}',
  'ui.catalogue.recent.line': '{0} {1} → {2} · {3} cassant · {4}'
};

afterEach(cleanup);

describe('CatalogueWithChanges', () => {
  it('opens the « Changements » page of an API from the recent changes panel and comes back to the catalogue', async () => {
    const apiChanges = vi.fn(async () => ({ comparisons: [aVersionComparison()], firstVersion: false, importedAt: null, verifiedAt: null, stale: false }));
    const api = fakeFoundryApi({
      catalogue: async () => ({ apis: [], verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'],
        recentChanges: [{ api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1, comparedAt: '2026-12-09T09:50:00Z' }] }),
      apiChanges
    });
    const { container } = render(<CatalogueWithChanges api={api} labels={labels} onRefusal={() => {}} />);
    await waitFor(() => expect(container.querySelector('#recent-changes li button')).not.toBeNull());
    fireEvent.click(container.querySelector('#recent-changes li button')!);
    expect(container.querySelector('#catalogue')).toBeNull();
    await waitFor(() => expect(container.querySelector('#changes article h3')?.textContent).toBe('v2.4.1 → v3.0.0'));
    expect(apiChanges).toHaveBeenCalledWith('acme-payments');
    fireEvent.click(container.querySelector('#changes nav.crumbs button')!);
    expect(container.querySelector('#changes')).toBeNull();
    await waitFor(() => expect(container.querySelector('#recent-changes li')).not.toBeNull());
  });

  it('shows the migration guides of the owner team under the « Changements » page of an API', async () => {
    const migrationGuideReview = vi.fn(async () => ({ team: 'payments-team', guides: [aMigrationGuide()] }));
    const api = fakeFoundryApi({
      catalogue: async () => ({ apis: [], verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'],
        recentChanges: [{ api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1, comparedAt: '2026-12-09T09:50:00Z' }] }),
      apiChanges: async () => ({ comparisons: [aVersionComparison()], firstVersion: false, importedAt: null, verifiedAt: null, stale: false }),
      migrationGuideReview
    });
    const { container } = render(<CatalogueWithChanges api={api} labels={labels} onRefusal={() => {}} />);
    await waitFor(() => expect(container.querySelector('#recent-changes li button')).not.toBeNull());
    fireEvent.click(container.querySelector('#recent-changes li button')!);
    await waitFor(() => expect(container.querySelector('#migration-guides article.guide h3')?.textContent).toBe('refunds.createPOST /payments/{paymentId}/refunds'));
    expect(migrationGuideReview).toHaveBeenCalledWith('acme-payments');
  });

  it('opens the page of the operations of an API from its card and comes back to the catalogue', async () => {
    const apiPage = vi.fn(async (name: string) => anApiPage({ name, operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements' }] }));
    const api = fakeFoundryApi({
      catalogue: async () => ({ apis: [{ name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] } }],
        verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'], recentChanges: [] }),
      apiPage
    });
    const { container } = render(<CatalogueWithChanges api={api} labels={labels} onRefusal={() => {}} />);
    await waitFor(() => expect(container.querySelector('#catalogue .api-card button.operations')).not.toBeNull());
    fireEvent.click(container.querySelector('#catalogue .api-card button.operations')!);
    expect(container.querySelector('#catalogue')).toBeNull();
    await waitFor(() => expect(container.querySelector('#operations .sidebar li button')?.getAttribute('title')).toBe('refunds.create'));
    expect(apiPage).toHaveBeenCalledWith('acme-payments');
    fireEvent.click(container.querySelector('#operations nav.crumbs button')!);
    expect(container.querySelector('#operations')).toBeNull();
    await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
  });

  it('opens on the page of the operation the search found, and comes back to the catalogue', async () => {
    const operationPage = vi.fn(async (name: string, operation: string) => anApiPage({ name,
      operations: [{ operation, key: 'GET /refunds/{refundId}', group: null }],
      operation: { operation, key: 'GET /refunds/{refundId}', group: null, fields: [] } }));
    const api = fakeFoundryApi({ operationPage });
    const { container } = render(<CatalogueWithChanges api={api} labels={labels} onRefusal={() => {}} opening={{ name: 'acme-payments', operation: 'refunds.get' }} />);
    expect(container.querySelector('#catalogue')).toBeNull();
    await waitFor(() => expect(operationPage).toHaveBeenCalledWith('acme-payments', 'refunds.get'));
    fireEvent.click(container.querySelector('#operations nav.crumbs button')!);
    await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
  });

  it('opens on the « Changements » page of an API a notice to the consumers points to, and comes back to the catalogue', async () => {
    const apiChanges = vi.fn(async () => ({ comparisons: [aVersionComparison()], firstVersion: false, importedAt: null, verifiedAt: null, stale: false }));
    const api = fakeFoundryApi({ apiChanges });
    const { container } = render(<CatalogueWithChanges api={api} labels={labels} onRefusal={() => {}}
      opening={{ page: 'changes', name: 'acme-payments', operation: null }} />);
    expect(container.querySelector('#catalogue')).toBeNull();
    await waitFor(() => expect(container.querySelector('#changes article h3')?.textContent).toBe('v2.4.1 → v3.0.0'));
    expect(apiChanges).toHaveBeenCalledWith('acme-payments');
    fireEvent.click(container.querySelector('#changes nav.crumbs button')!);
    await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
  });

  it('shows under « Partenaires » who the API is open to outside (FR-601)', async () => {
    const partnerOpenings = vi.fn(async (name: string) => ({ api: name, changeable: false, missingRightIn: null, companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: true }], decisions: [], masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0 }));
    const api = fakeFoundryApi({ partnerOpenings });
    render(<CatalogueWithChanges api={api} labels={{ ...labels, 'ui.api.tab.partners': 'Partenaires', 'ui.partners.title': 'Ouverture aux partenaires' }}
      onRefusal={() => {}} opening={{ name: 'acme-payments', operation: null }} />);
    fireEvent.click(await screen.findByRole('tab', { name: 'Partenaires' }));
    expect(await screen.findByRole('region', { name: 'Ouverture aux partenaires' })).not.toBeNull();
    expect(partnerOpenings).toHaveBeenCalledWith('acme-payments');
    expect(screen.getByRole('row', { name: /Lumen Bank/ })).not.toBeNull();
  });

  it('opens the proposed contract of an API without contract from its card and comes back to the catalogue', async () => {
    const proposedApiContract = vi.fn(async () => ({ name: 'loyalty-points', version: '0.1.0', owner: { kind: 'team' as const, teams: ['loyalty-team'] },
      proposedContract: { state: 'inReview' as const, at: '2026-12-04T09:30:00Z' }, operations: [{ method: 'POST', path: '/points', fields: [] }] }));
    const api = fakeFoundryApi({
      catalogue: async () => ({ apis: [{ name: 'loyalty-points', version: '0.1.0', protocol: 'REST', owner: { kind: 'team', teams: ['loyalty-team'] }, importedAt: null,
        audit: { errors: null, warnings: null, auditedAt: null, failedAt: null }, proposedContract: { state: 'inReview', at: '2026-12-04T09:30:00Z' } }],
      verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'], recentChanges: [] }),
      proposedApiContract
    });
    const { container } = render(<CatalogueWithChanges api={api} labels={labels} onRefusal={() => {}} />);
    await waitFor(() => expect(container.querySelector('#catalogue .api-card button.proposal')).not.toBeNull());
    fireEvent.click(container.querySelector('#catalogue .api-card button.proposal')!);
    expect(container.querySelector('#catalogue')).toBeNull();
    await waitFor(() => expect(container.querySelector('#proposed-contract article h3')?.textContent).toBe('POST /points'));
    expect(proposedApiContract).toHaveBeenCalledWith('loyalty-points');
    fireEvent.click(container.querySelector('#proposed-contract nav.crumbs button')!);
    expect(container.querySelector('#proposed-contract')).toBeNull();
    await waitFor(() => expect(container.querySelector('#catalogue .api-card button.proposal')).not.toBeNull());
  });

  it('opens the « Changements » page of an API from its name', async () => {
    const apiChanges = vi.fn(async () => ({ comparisons: [], firstVersion: true, importedAt: null, verifiedAt: null, stale: false }));
    const api = fakeFoundryApi({
      catalogue: async () => ({ apis: [{ name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] } }],
        verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'], recentChanges: [] }),
      apiChanges
    });
    const { container } = render(<CatalogueWithChanges api={api} labels={labels} onRefusal={() => {}} />);
    await waitFor(() => expect(container.querySelector('#catalogue .api-card h3 button')).not.toBeNull());
    fireEvent.click(container.querySelector('#catalogue .api-card h3 button')!);
    await waitFor(() => expect(apiChanges).toHaveBeenCalledWith('acme-payments'));
    expect(container.querySelector('#changes')).not.toBeNull();
    expect(container.querySelector('#proposed-contract')).toBeNull();
  });

  it('opens on « Changements », the recent changes alone, and comes back to them from the « Changements » page of an API', async () => {
    const apiChanges = vi.fn(async () => ({ comparisons: [aVersionComparison()], firstVersion: false, importedAt: null, verifiedAt: null, stale: false }));
    const api = fakeFoundryApi({
      catalogue: async () => ({ apis: [], verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'],
        recentChanges: [{ api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1, comparedAt: '2026-12-09T09:50:00Z' }] }),
      apiChanges
    });
    const { container } = render(<CatalogueWithChanges api={api} labels={labels} onRefusal={() => {}} home="changes" />);
    expect(container.querySelector('#catalogue')).toBeNull();
    expect(container.querySelector('#recent-changes-page h2')?.textContent).toBe('Changements');
    await waitFor(() => expect(container.querySelector('#recent-changes li button')).not.toBeNull());
    fireEvent.click(container.querySelector('#recent-changes li button')!);
    await waitFor(() => expect(container.querySelector('#changes article h3')?.textContent).toBe('v2.4.1 → v3.0.0'));
    expect(apiChanges).toHaveBeenCalledWith('acme-payments');
    fireEvent.click(container.querySelector('#changes nav.crumbs button')!);
    await waitFor(() => expect(container.querySelector('#recent-changes-page #recent-changes li')).not.toBeNull());
    expect(container.querySelector('#catalogue')).toBeNull();
  });
});

let closed: ClosedApiClaim[] = [];
afterEach(() => {
  closed = [];
});
const mount = async (kind: 'common' | 'unknown', teamSpace?: string) => {
  const known = fakeFoundryApi();
  const page = await known.apiPage('api-stock');
  const claims = { claimApi: vi.fn(known.claimApi), apiClaim: vi.fn(async () => ({ claimable: true, withdrawable: false, claim: null })) };
  const api = fakeFoundryApi({ ...claims, closedApiClaims: async () => ({ claims: closed }), apiPage: async (): Promise<ApiPage> => ({ ...page, name: 'api-stock', owner: { ...page.owner, kind, teams: [] } }) });
  render(<CatalogueWithChanges api={api} labels={{}} onRefusal={vi.fn()} opening={{ name: 'api-stock', operation: null }} teamSpace={teamSpace} />);
  await act(async () => undefined);
  return claims;
};
const button = () => screen.queryByRole('button', { name: 'ui.claim.action' });

describe('the claim on the page of an API', () => {
  it('is offered to the team space the person works in when no team owns the API', async () => {
    const { claimApi } = await mount('common', 'paiements');
    await act(async () => fireEvent.click(button()!));
    expect(claimApi).toHaveBeenCalledWith('api-stock');
    expect(screen.getByRole('button', { name: 'ui.claim.withdraw' })).toBeTruthy();
  });

  it('is asked of nobody without a team space, who claims nothing', async () => {
    const { apiClaim } = await mount('common');
    expect(button()).toBeNull();
    expect(apiClaim).not.toHaveBeenCalled();
  });

  it('closed with an archived space is told to its member, who works in no space any more (A2.2)', async () => {
    closed = [{ space: 'livraison', person: 'Karim', at: '2027-01-12T12:00:00Z' }];
    const { apiClaim } = await mount('common');
    expect(screen.getByRole('region', { name: 'ui.claim.closed.archived' })).toBeTruthy();
    expect(apiClaim).not.toHaveBeenCalled();
  });

  it('is told, not explained, on the page of an API whose owner is not « none »', async () => {
    await mount('unknown', 'paiements');
    expect(screen.queryByText(/ui.claim/)).toBeNull();
  });
});

describe('the claims to validate beside the catalogue', () => {
  const claim = { id: 'c1', api: 'api-stock', space: 'paiements', at: '2027-01-12T12:00:00Z', obstacle: null };
  const open = async (teamSpace?: string, home: 'catalogue' | 'changes' = 'catalogue') => {
    const known = fakeFoundryApi();
    const asked = { catalogue: vi.fn(known.catalogue), otherTeamClaims: vi.fn(async () => ({ claims: [claim] })) };
    render(<CatalogueWithChanges api={fakeFoundryApi(asked)} labels={{}} onRefusal={vi.fn()} home={home} teamSpace={teamSpace} />);
    await act(async () => undefined);
    return asked;
  };

  it('are listed for who works in a team space, and the catalogue is read again once one is validated', async () => {
    const { catalogue } = await open('checkout');
    expect(catalogue).toHaveBeenCalledTimes(1);
    await act(async () => fireEvent.click(screen.getByRole('button', { name: 'ui.admin.claims.validateFor' })));
    expect(catalogue).toHaveBeenCalledTimes(2);
    expect(screen.getByText('ui.admin.apis.said.assigned')).toBeTruthy();
  });

  it('are asked of nobody without a team space, nor on the page of the recent changes', async () => {
    expect((await open()).otherTeamClaims).not.toHaveBeenCalled();
    cleanup();
    expect((await open('checkout', 'changes')).otherTeamClaims).not.toHaveBeenCalled();
  });
});
