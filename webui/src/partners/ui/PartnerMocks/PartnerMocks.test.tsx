import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { PartnerMocksViewModel } from '../usePartnerMocksViewModel/usePartnerMocksViewModel';
import { PartnerMocks } from './PartnerMocks';

const labels: Record<string, string> = { 'ui.partners.mocks': 'Mocks des partenaires', 'ui.partners.mocks.none': 'Il n\'y a pas de mock.' };
const viewModel = (overrides: Partial<PartnerMocksViewModel> = {}): PartnerMocksViewModel =>
  ({ label: key => labels[key] ?? key, shown: true, lines: [], unread: null, ...overrides });

afterEach(cleanup);

describe('PartnerMocks', () => {
  it('shows nothing before the mocks are read', () => {
    render(<PartnerMocks viewModel={viewModel({ shown: false })} />);
    expect(screen.queryByRole('region')).toBeNull();
  });

  it('shows one line per mock, and asks nothing of the person', () => {
    render(<PartnerMocks viewModel={viewModel({ lines: [
      { key: 'lumen', text: 'mock Lumen Bank importé · v2.3.0', imported: true }, { key: 'norda', text: 'mock Norda Bank en préparation', imported: false }
    ] })} />);
    const list = within(screen.getByRole('region', { name: 'Mocks des partenaires' })).getByRole('list', { name: 'Mocks des partenaires' });
    expect(within(list).getAllByRole('listitem').map(line => line.textContent)).toEqual(['mock Lumen Bank importé · v2.3.0', 'mock Norda Bank en préparation']);
    expect(screen.queryByRole('button')).toBeNull();
    expect(screen.queryByRole('status')).toBeNull();
  });

  it('says that there is none, and that Microcks does not answer', () => {
    render(<PartnerMocks viewModel={viewModel({ unread: 'Microcks ne répond pas' })} />);
    expect(screen.getByText('Il n\'y a pas de mock.')).not.toBeNull();
    expect(screen.getByRole('status').textContent).toBe('Microcks ne répond pas');
  });
});
