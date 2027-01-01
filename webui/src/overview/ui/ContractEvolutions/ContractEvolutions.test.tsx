import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ReadOnlyReason } from '../../../shared/ChangeButton/ChangeButton';
import type { EvolutionRow } from '../../application/contractEvolutions';
import type { ContractEvolutionsZone } from '../useContractEvolutions/useContractEvolutions';
import { ContractEvolutions } from './ContractEvolutions';

const row: EvolutionRow = {
  key: 'e1', api: 'acme-payments 2.3.0', by: 'Karim, of checkout-team, with claude-code', proposed: 'proposed on 2027-01-12 at 09:00',
  reason: 'Checkout has to refund the double debits <b>now</b>', read: 'Read the change',
  changes: [{ key: 0, from: 'From line 11', lines: [{ key: 0, kind: 'removed', text: '- enum: [FRAUD]' }, { key: 1, kind: 'added', text: '+ enum: [FRAUD, DUPLICATE]' }] }],
  decided: null
};
const zone = (parts: Partial<ContractEvolutionsZone> = {}): ContractEvolutionsZone => ({
  title: 'Changes agents propose', intro: 'Accepting opens a pull request.', waiting: [row], decided: null, unavailable: null, refusal: null, outcome: null,
  deciding: false, accept: () => undefined, reject: () => undefined, ...parts
});
const labels: Record<string, string> = {
  'ui.overview.contractEvolutions.accept': 'Accept', 'ui.overview.contractEvolutions.reject': 'Reject', 'ui.overview.contractEvolutions.reject.reason': 'Why',
  'ui.overview.contractEvolutions.reject.confirm': 'Reject this change', 'ui.overview.contractEvolutions.pullRequest': 'Read the pull request'
};
const show = (parts: Partial<ContractEvolutionsZone> = {}) => render(<ContractEvolutions zone={zone(parts)} label={key => labels[key] ?? key} />);

afterEach(cleanup);

describe('ContractEvolutions', () => {
  it('writes who asks for what, why, and the lines that change, as texts', () => {
    show();
    const item = within(screen.getByRole('region', { name: 'Changes agents propose' })).getByRole('listitem');
    expect(within(item).getByText('acme-payments 2.3.0')).toBeTruthy();
    expect(item.textContent).toContain('Karim, of checkout-team, with claude-code · proposed on 2027-01-12 at 09:00');
    expect(within(item).getByText('Checkout has to refund the double debits <b>now</b>')).toBeTruthy();
    expect(within(item).getByText('Read the change')).toBeTruthy();
    expect(within(item).getByText('From line 11')).toBeTruthy();
    expect([within(item).getByText('- enum: [FRAUD]').className, within(item).getByText('+ enum: [FRAUD, DUPLICATE]').className]).toEqual(['removed', 'added']);
  });

  it('says so when they could not be read, without a list', () => {
    show({ waiting: [], unavailable: 'Not read this time.' });
    expect(screen.getByText('Not read this time.')).toBeTruthy();
    expect(screen.queryByRole('list')).toBeNull();
  });

  it('accepts a change, or rejects it with the reason written or without (#551)', () => {
    const [accept, reject] = [vi.fn(), vi.fn()];
    show({ accept, reject });
    fireEvent.click(screen.getByRole('button', { name: 'Accept' }));
    expect(accept.mock.calls).toEqual([['e1']]);
    fireEvent.click(screen.getByText('Reject'));
    expect(screen.getByRole('textbox', { name: 'Why' }).getAttribute('maxlength')).toBe('2000');
    fireEvent.click(screen.getByRole('button', { name: 'Reject this change' }));
    fireEvent.change(screen.getByRole('textbox', { name: 'Why' }), { target: { value: 'another API does it' } });
    fireEvent.click(screen.getByRole('button', { name: 'Reject this change' }));
    // The page stays where it is: the browser sends no form.
    expect(fireEvent.submit(screen.getByRole<HTMLTextAreaElement>('textbox', { name: 'Why' }).form!)).toBe(false);
    expect(reject.mock.calls.slice(0, 2)).toEqual([['e1', ''], ['e1', 'another API does it']]);
  });

  it('decides nothing while a decision waits for its answer, nor for a reader of the team space (#551)', () => {
    const buttons = () => screen.getAllByRole<HTMLButtonElement>('button').map(button => [button.textContent, button.disabled]);
    show({ deciding: true });
    expect(buttons()).toEqual([['Accept', true], ['Reject this change', true]]);
    cleanup();
    render(<ReadOnlyReason value="reader"><ContractEvolutions zone={zone()} label={key => labels[key] ?? key} /></ReadOnlyReason>);
    expect(buttons()).toEqual([['Accept', true], ['Reject this change', true]]);
  });

  it('says what the decision did, with its pull request, or why Foundry refused it (#551)', () => {
    show({ outcome: { text: 'Accepted by Inès', rejection: null, pullRequest: 'https://github.com/payments/apis/pull/42' } });
    const said = screen.getByRole('status');
    expect(said.textContent).toContain('Accepted by Inès');
    expect(within(said).getByRole('link', { name: 'Read the pull request' }).getAttribute('href')).toBe('https://github.com/payments/apis/pull/42');
    cleanup();
    show({ refusal: 'The contract changed.' });
    expect(screen.getByRole('alert').textContent).toBe('The contract changed.');
    expect(screen.getByRole('status').textContent).toBe('');
  });

  it('keeps the decided ones apart, folded, each with who decided, the reason of a rejection, and nothing left to decide (#551)', () => {
    show({ waiting: [], decided: { title: '2 already decided', rows: [
      { ...row, decided: { text: 'Rejected by Inès', rejection: 'Reason: another API', pullRequest: null } },
      { ...row, key: 'e2', decided: { text: 'Accepted by Inès', rejection: null, pullRequest: 'https://github.com/payments/apis/pull/42' } }
    ] } });
    expect(screen.getByText('2 already decided').closest('details')?.open).toBe(false);
    const [rejected, accepted] = screen.getAllByRole('listitem', { hidden: true });
    expect([rejected?.textContent?.includes('Rejected by Inès'), rejected?.textContent?.includes('Reason: another API')]).toEqual([true, true]);
    expect(within(rejected!).queryByText('Read the pull request')).toBeNull();
    // Nothing is said of a reason when none was given.
    expect(within(accepted!).getAllByRole('paragraph', { hidden: true }).map(text => text.textContent)).not.toContain('');
    expect(within(accepted!).getByRole('link', { hidden: true }).getAttribute('href')).toBe('https://github.com/payments/apis/pull/42');
    expect(screen.queryAllByRole('button', { hidden: true })).toEqual([]);
  });
});
