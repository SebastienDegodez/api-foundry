import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { aDivergenceFollowUps, aDivergenceList, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import type { FollowUp } from '../../shared/kernel/foundry';
import { operations } from '../application/divergences';
import { DivergenceReviewScreen, type DivergenceReviewScreenProps } from './DivergenceReviewScreen';

const labels = {
  'ui.tab.audit': 'Quality',
  'ui.divergence.differences': 'Field-level differences',
  'ui.divergence.declaredContract': 'Declared contract',
  'ui.divergence.observedTraffic': 'Observed traffic',
  'ui.divergence.calls': '{0} calls',
  'ui.divergence.unread': '{0} calls not read',
  'ui.divergence.declared.none': 'not declared',
  'ui.divergence.declared.required': 'required',
  'ui.divergence.observed.required-field-absent': 'absent in {0} of {1} calls',
  'ui.divergence.observed.header-not-declared': 'present in {0} of {1} calls',
  'ui.divergence.evidence.none': 'No trace kept',
  'ui.divergence.evidence.more': '{0} more traces',
  'ui.divergence.impact.breaking': '✕ Breaking',
  'ui.divergence.impact.non-breaking': '! Non-breaking',
  'ui.divergence.level.error': 'Error',
  'ui.divergence.level.info': 'Info',
  'ui.followUp.heading': 'Who is right?',
  'ui.followUp.divergence': 'Divergence',
  'ui.followUp.createPr': 'Create the pull request',
  'ui.followUp.proposeTest': 'Propose the test',
  'ui.followUp.ignoreRule': 'Ignore this rule',
  'ui.followUp.contractOutdated': 'The contract is outdated',
  'ui.followUp.implementationSuspect': 'The implementation looks wrong',
  'ui.followUp.test.heading': 'Microcks test of {0}',
  'ui.followUp.test.link': 'Open the test',
  'ui.followUp.state.alert': 'Alert · {0}',
  'ui.followUp.pr.on-demand': 'PR on demand',
  'ui.preview.crumbs': 'Breadcrumb'
};
const [creation, reading] = operations(aDivergenceList()) as [DivergenceReviewScreenProps['operation'], DivergenceReviewScreenProps['operation']];

afterEach(cleanup);

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<DivergenceReviewScreenProps> = {}) {
  const onBack = vi.fn();
  const onAnswered = vi.fn();
  render(<DivergenceReviewScreen api={fakeFoundryApi(overrides)} labels={labels} operation={creation} followUps={aDivergenceFollowUps()} onAnswered={onAnswered}
    onBack={onBack} onRefusal={() => {}} renderCorrection={(_preview, back) => <button type="button" onClick={back}>Back from the update</button>} {...input} />);
  return { onBack, onAnswered };
}

const title = () => screen.getByRole('heading', { level: 2 });
const back = () => within(screen.getByRole('navigation', { name: 'Breadcrumb' })).getByRole('button', { name: 'Quality' }) as HTMLButtonElement;

describe('DivergenceReviewScreen', () => {
  it('opens on the title of the operation, with its differences, what the contract declares and what the traffic shows', () => {
    setup();
    expect(document.activeElement).toBe(title());
    expect(title().textContent).toMatch(/Payments API 1\.0\.0 POST \/payments ✕ Breaking$/);
    expect(screen.getByText('40 calls')).toBeTruthy();
    expect(screen.getByText('2 calls not read')).toBeTruthy();
    const rows = within(screen.getByRole('table')).getAllByRole('row').slice(1);
    expect(rows.map(row => within(row).getAllByRole('cell').map(cell => cell.textContent))).toEqual([
      expect.arrayContaining(['required, string (email)', 'absent in 37 of 40 calls', '✕ Breaking', 'Alert · PR on demand']),
      expect.arrayContaining(['not declared', 'present in 40 of 40 calls', '! Non-breaking', 'PR on demand'])]);
    expect(screen.getByText('4bf92f35…0e4736').getAttribute('title')).toBe('4bf92f3577b34da6a3ce929d0e0e4736');
    expect(screen.getByText(/36 more traces/)).toBeTruthy();
    expect(screen.getByText('No trace kept')).toBeTruthy();
  });

  it('asks about the divergence the person came for', () => {
    setup({}, { first: 1 });
    expect((screen.getByRole('combobox') as HTMLSelectElement).selectedOptions[0]?.textContent).toBe('201 · header x-request-id');
  });

  it('goes back, unless a choice of « Who is right? » is being sent', async () => {
    let answer!: (followUp: FollowUp) => void;
    const { onBack, onAnswered } = setup({ decideDivergence: () => new Promise(resolve => { answer = resolve; }) });
    fireEvent.click(screen.getByRole('button', { name: 'Ignore this rule' }));
    expect(back().disabled).toBe(true);
    const ignored = { ...aDivergenceFollowUps().followUps[0]!, treatment: 'ignore' };
    await act(async () => answer(ignored));
    expect(onAnswered).toHaveBeenCalledWith(ignored);
    fireEvent.click(back());
    expect(onBack).toHaveBeenCalledTimes(1);
  });

  it('gives its place to the update of the contract, and takes the focus again on return', async () => {
    setup();
    fireEvent.click(screen.getByRole('button', { name: 'Create the pull request' }));
    fireEvent.click(await screen.findByRole('button', { name: 'Back from the update' }));
    expect(document.activeElement).toBe(title());
  });

  it('proposes the Microcks test of an operation when the implementation looks wrong, and changes nothing', async () => {
    setup({}, { operation: reading });
    fireEvent.click(screen.getByLabelText('The implementation looks wrong', { exact: false }));
    fireEvent.click(screen.getByRole('button', { name: 'Propose the test' }));
    await waitFor(() => expect(screen.getByRole('heading', { name: 'Microcks test of GET /payments/{id}' })).toBeTruthy());
    const link = screen.getByRole('link', { name: 'Open the test' });
    expect([link.getAttribute('href'), link.getAttribute('target'), link.getAttribute('rel')]).toEqual(['https://microcks.acme.test/#/tests', '_blank', 'noopener noreferrer']);
    expect(screen.queryByRole('button', { name: 'Back from the update' })).toBeNull();
  });
});
