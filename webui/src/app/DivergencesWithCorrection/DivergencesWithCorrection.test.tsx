import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { aCorrection, aDivergenceFollowUps, aDivergenceList, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { DivergencesWithCorrection } from './DivergencesWithCorrection';

const labels = {
  'ui.divergences.reviewOf': 'Review {0} of {1}',
  'ui.followUp.createPr': 'Create the pull request',
  'ui.followUp.crumb': 'Contract vs traffic',
  'ui.correction.heading': 'Review the changes',
  'ui.correction.open': 'Open PR on {0}',
  'ui.correction.opened': 'Pull request opened:',
  'ui.back': 'Back',
  'ui.preview.crumbs': 'Breadcrumb'
};

afterEach(cleanup);

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const api = fakeFoundryApi({ fieldDivergences: async () => aDivergenceList(), divergenceFollowUps: async () => aDivergenceFollowUps(), ...overrides });
  return render(<DivergencesWithCorrection api={api} labels={labels} saveFile={() => {}} onRefusal={vi.fn()} />);
}

describe('DivergencesWithCorrection', () => {
  it('previews the update of the contract in place of the zones, opens its pull request and comes back to the operation', async () => {
    const openDivergenceContractUpdate = vi.fn(async () => ({ address: 'https://github.com/acme/payments/pull/31', branch: 'foundry/update' }));
    const divergenceContractUpdate = vi.fn(async () => aCorrection({ apiName: 'Payments API', apiVersion: '1.0.0', digest: 'ab12' }));
    const { container } = setup({ openDivergenceContractUpdate, divergenceContractUpdate });
    await waitFor(() => expect(container.querySelectorAll('#divergence-list tbody tr')).toHaveLength(3));
    fireEvent.click(container.querySelector('button[aria-label="Review POST /payments of Payments API 1.0.0"]')!);
    fireEvent.click(screen.getByText('Create the pull request'));
    await waitFor(() => expect(container.querySelector('#correction')).not.toBeNull());
    expect(divergenceContractUpdate).toHaveBeenCalledWith('Payments API', '1.0.0');
    // The header stays, the zones are replaced, and Back says where it goes.
    expect(container.querySelector('#divergences header.heading')).not.toBeNull();
    expect(container.querySelector('#divergence-detail')).toBeNull();
    expect(container.querySelector('#correction .crumbs .link')?.textContent).toBe('Contract vs traffic');
    fireEvent.click(screen.getByText('Open PR on GitHub'));
    await waitFor(() => expect(container.querySelector('.opened a')?.getAttribute('href')).toBe('https://github.com/acme/payments/pull/31'));
    expect(openDivergenceContractUpdate).toHaveBeenCalledWith(expect.objectContaining({ apiName: 'Payments API', apiVersion: '1.0.0', digest: 'ab12' }));
    fireEvent.click(within(container.querySelector('#correction .actions') as HTMLElement).getByText('Back'));
    expect(container.querySelector('#correction')).toBeNull();
    expect(container.querySelector('#divergence-detail h2 code.operation')?.textContent).toBe('POST /payments');
  });
});
