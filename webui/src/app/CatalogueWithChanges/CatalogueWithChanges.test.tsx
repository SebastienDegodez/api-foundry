import { cleanup, fireEvent, render, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { aVersionComparison, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { CatalogueWithChanges } from './CatalogueWithChanges';

const labels = {
  'ui.changes.versions': '{0} → {1}',
  'ui.catalogue.recent.line': '{0} {1} → {2} · {3} cassant · {4}'
};

afterEach(cleanup);

describe('CatalogueWithChanges', () => {
  it('opens the « Changements » page of an API from the recent changes panel and comes back to the catalogue', async () => {
    const apiChanges = vi.fn(async () => ({ comparisons: [aVersionComparison()], firstVersion: false, importedAt: null }));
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
});
