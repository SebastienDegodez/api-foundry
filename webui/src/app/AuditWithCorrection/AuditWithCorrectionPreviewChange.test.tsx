import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { aCorrection, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import type { AuditViewModel } from '../../audit/ui/useAuditViewModel';

let correcting = aCorrection();

vi.mock('../../audit/ui/useAuditViewModel', () => ({
  useAuditViewModel: () => ({ correcting, closeCorrection: () => {} } as unknown as AuditViewModel)
}));

const { AuditWithCorrection } = await import('./AuditWithCorrection');

const labels = { 'ui.correction.heading': 'Review the changes', 'ui.correction.open': 'Open PR on {0}', 'ui.correction.opened': 'Pull request opened:', 'ui.back': 'Back' };

afterEach(cleanup);

describe('AuditWithCorrection when the correction it previews changes in place', () => {
  it('starts the new preview afresh, without the pull request opened for the previous one', async () => {
    const api = fakeFoundryApi({ openContractCorrection: async () => ({ address: 'https://github.com/acme/payments/pull/21', branch: 'foundry/fix' }) });
    const props = { api, labels, saveFile: () => {}, onAudited: () => {}, onRefusal: () => {} };
    const { container, rerender } = render(<AuditWithCorrection {...props} />);
    fireEvent.click(screen.getByText('Open PR on GitHub'));
    await waitFor(() => expect(container.querySelector('.opened')).not.toBeNull());
    correcting = aCorrection({ contract: 'git:contracts/orders.yaml', digest: '9a1c' });
    rerender(<AuditWithCorrection {...props} />);
    expect(container.querySelector('#correction')).not.toBeNull();
    expect(container.querySelector('.opened')).toBeNull();
  });
});
