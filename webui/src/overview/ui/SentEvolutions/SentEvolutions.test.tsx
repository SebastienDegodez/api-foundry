import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { SentEvolutionRow } from '../../application/contractEvolutions';
import { SentEvolutions } from './SentEvolutions';

const row: SentEvolutionRow = {
  key: 'e1', api: 'acme-payments 2.3.0', by: 'Karim, with claude-code', proposed: 'proposed on 2027-01-12 at 09:00', reason: 'double debits',
  state: 'Rejected', pullRequest: null
};
const label = (key: string) => (key === 'ui.overview.contractEvolutions.pullRequest' ? 'Read the pull request' : key);

afterEach(cleanup);

describe('SentEvolutions', () => {
  it('says what became of each change the agents of the team asked for, with its pull request once accepted (#551)', () => {
    const accepted = { ...row, key: 'e2', state: 'Accepted', pullRequest: 'https://github.com/payments/apis/pull/42' };
    render(<SentEvolutions zone={{ title: 'Asked', intro: 'What became of them.', rows: [row, accepted], unavailable: null }} label={label} />);
    const zone = screen.getByRole('region', { name: 'Asked' });
    expect(within(zone).getByText('What became of them.')).toBeTruthy();
    const [first, second] = within(zone).getAllByRole('listitem');
    for (const said of ['acme-payments 2.3.0', 'Karim, with claude-code · proposed on 2027-01-12 at 09:00', 'double debits', 'Rejected']) {
      expect(first?.textContent).toContain(said);
    }
    expect(within(first!).queryByText('Read the pull request')).toBeNull();
    expect(within(second!).getByRole('link', { name: 'Read the pull request' }).getAttribute('href')).toBe('https://github.com/payments/apis/pull/42');
  });

  it('says so when they could not be read, without a list', () => {
    render(<SentEvolutions zone={{ title: 'Asked', intro: '', rows: [], unavailable: 'Not read.' }} label={label} />);
    expect(screen.getByText('Not read.')).toBeTruthy();
    expect(screen.queryByRole('list')).toBeNull();
  });
});
