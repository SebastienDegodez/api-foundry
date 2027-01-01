import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { EvolutionRow } from '../../application/contractEvolutions';
import { ContractEvolutions } from './ContractEvolutions';

const row: EvolutionRow = {
  key: 'e1', api: 'acme-payments 2.3.0', by: 'Karim, of checkout-team, with claude-code', proposed: 'proposed on 2027-01-12 at 09:00',
  reason: 'Checkout has to refund the double debits <b>now</b>', read: 'Read the change',
  changes: [{ key: 0, from: 'From line 11', lines: [{ key: 0, kind: 'removed', text: '- enum: [FRAUD]' }, { key: 1, kind: 'added', text: '+ enum: [FRAUD, DUPLICATE]' }] }]
};

afterEach(cleanup);

describe('ContractEvolutions', () => {
  it('writes who asks for what, why, and the lines that change, as texts', () => {
    render(<ContractEvolutions zone={{ title: 'Changes agents propose', intro: 'Nothing changed yet.', rows: [row], unavailable: null }} />);
    const zone = screen.getByRole('region', { name: 'Changes agents propose' });
    const item = within(zone).getByRole('listitem');
    expect(within(item).getByText('acme-payments 2.3.0')).toBeTruthy();
    expect(item.textContent).toContain('Karim, of checkout-team, with claude-code · proposed on 2027-01-12 at 09:00');
    expect(within(item).getByText('Checkout has to refund the double debits <b>now</b>')).toBeTruthy();
    const change = within(item).getByRole('group');
    expect(within(change).getByText('Read the change')).toBeTruthy();
    expect(within(change).getByText('From line 11')).toBeTruthy();
    expect([within(change).getByText('- enum: [FRAUD]').className, within(change).getByText('+ enum: [FRAUD, DUPLICATE]').className]).toEqual(['removed', 'added']);
  });

  it('says so when they could not be read, without a list', () => {
    render(<ContractEvolutions zone={{ title: 'Changes agents propose', intro: 'Nothing changed yet.', rows: [], unavailable: 'Not read this time.' }} />);
    expect(screen.getByText('Not read this time.')).toBeTruthy();
    expect(screen.queryByRole('list')).toBeNull();
  });
});
