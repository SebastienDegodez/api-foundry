import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { aDivergenceFollowUps, aDivergenceList, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { DivergencesScreen } from './DivergencesScreen';

const labels = {
  'ui.tab.divergences': 'Contract vs traffic',
  'ui.divergences.title': 'Contract vs traffic',
  'ui.divergences.fields': 'Field-level divergences',
  'ui.divergences.filter.all': 'All',
  'ui.divergences.filter.breaking': 'Breaking',
  'ui.divergences.filter.non-breaking': 'Non-breaking',
  'ui.divergences.review': 'Review',
  'ui.divergences.reviewOf': 'Review {0} of {1}',
  'ui.divergences.none': 'No divergence',
  'ui.divergences.unmatched.none': 'Every flow is claimed',
  'ui.divergences.secondary.none': 'No secondary source',
  'ui.divergences.compare': 'Run comparison now',
  'ui.divergence.finding.required-field-absent': '{0} absent in {1} of {2} calls',
  'ui.divergence.finding.header-not-declared': 'header {0} not declared',
  'ui.divergence.observed.required-field-absent': 'absent in {0} of {1} calls',
  'ui.divergence.observed.header-not-declared': 'present in {0} of {1} calls',
  'ui.divergence.impact.breaking': '✕ Breaking',
  'ui.divergence.impact.non-breaking': '! Non-breaking',
  'ui.followUp.heading': 'Who is right?',
  'ui.followUp.createPr': 'Create the pull request',
  'ui.followUp.proposeTest': 'Propose the test',
  'ui.followUp.crumb': 'Contract vs traffic',
  'ui.followUp.contractOutdated': 'The contract is outdated',
  'ui.followUp.implementationSuspect': 'The implementation looks wrong',
  'ui.followUp.test.heading': 'Microcks test of {0}',
  'ui.followUp.test.link': 'Open the test',
  'ui.back': 'Back',
  'ui.preview.crumbs': 'Breadcrumb'
};

afterEach(cleanup);

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const api = fakeFoundryApi({ fieldDivergences: async () => aDivergenceList(), divergenceFollowUps: async () => aDivergenceFollowUps(), ...overrides });
  const onRefusal = vi.fn();
  const view = render(<DivergencesScreen api={api} labels={labels} renderCorrection={() => <section id="correction" />} onRefusal={onRefusal} />);
  return { ...view, api, onRefusal };
}

describe('DivergencesScreen', () => {
  it('writes the zones of the Svelte screen with their ids and classes', async () => {
    const { container } = setup();
    await waitFor(() => expect(container.querySelectorAll('#divergence-list tbody tr')).toHaveLength(3));
    expect(container.querySelector('section#divergences.divergences')?.getAttribute('aria-label')).toBe('Contract vs traffic');
    expect(container.querySelector('header.zone.heading h2')?.textContent).toBe('Contract vs traffic');
    expect(container.querySelector('#field-divergences h3')?.textContent).toBe('Field-level divergences');
    expect(container.querySelector('#divergence-filters')?.getAttribute('role')).toBe('group');
    expect([...container.querySelectorAll('#divergence-filters .filter')].map(button => button.textContent)).toEqual(['All 3', 'Breaking 1', 'Non-breaking 2']);
    expect(container.querySelector('#divergence-filters .filter[aria-pressed="true"]')?.textContent).toBe('All 3');
    const first = container.querySelector('#divergence-list tbody tr')!;
    expect(first.className).toBe('divergence breaking');
    expect(first.querySelector('td.api-cell .api-chip .api')?.textContent).toBe('Payments API 1.0.0');
    expect(first.querySelector('code.operation')?.textContent).toBe('POST /payments');
    expect(first.querySelector('.unread')?.textContent).toBe('ui.divergence.unread');
    expect(first.querySelector('td.finding')?.textContent).toBe('customer.email absent in 37 of 40 calls');
    expect(first.querySelector('td.impact.breaking')?.textContent).toBe('✕ Breaking');
    expect(first.querySelector('td.level.error')).not.toBeNull();
    expect(first.querySelector('td.follow-up')?.textContent).toBe('ui.followUp.state.alert');
    expect(container.querySelector('#contract-coverage h3')?.textContent).toBe('ui.coverage.traffic.title');
    expect(container.querySelector('#secondary-sources')).not.toBeNull();
    expect(container.querySelector('#unmatched-traffic')).not.toBeNull();
    await waitFor(() => expect(container.querySelector('#secondary-sources .muted')?.textContent).toBe('No secondary source'));
    await waitFor(() => expect(container.querySelector('#unmatched-traffic p.muted:last-child')?.textContent).toBe('Every flow is claimed'));
  });

  it('puts « Run comparison now » in the heading, the filters above the list, and the secondary sources beside the unmatched traffic', async () => {
    const fieldDivergences = vi.fn(async () => aDivergenceList());
    const { container } = setup({ fieldDivergences });
    await waitFor(() => expect(screen.getByRole('button', { name: 'Run comparison now' })).toHaveProperty('disabled', false));
    expect(container.querySelector('#divergences > header.heading > button.compare')).not.toBeNull();
    expect(container.querySelector('#divergences > #divergence-filters + #field-divergences')).not.toBeNull();
    expect([...container.querySelectorAll('#divergences > .columns > section')].map(zone => zone.id)).toEqual(['secondary-sources', 'unmatched-traffic']);
    fireEvent.click(screen.getByRole('button', { name: 'Run comparison now' }));
    await waitFor(() => expect(fieldDivergences).toHaveBeenCalledTimes(2));
  });

  it('shows the counts every replica kept, summed, under the coverage, and « no traffic observed » for an operation nobody called', async () => {
    const trafficCounts = async () => ({
      countedAt: '2026-12-09T10:28:41Z', windowDays: 7, windowHours: 168,
      apis: [{
        apiName: 'Payments API', apiVersion: '1.0.0', operations: [
          {
            operation: 'POST /refunds', traffic: 'observed', impact: 'breaking', calls: 1240,
            fields: [{ part: 'request', field: 'amount', calls: 1240 }],
            divergences: [{ part: 'response', location: 'body', field: 'refundId', rule: 'required-field-absent', impact: 'breaking', calls: 3 }],
            breaking: 3, nonBreaking: 0
          },
          { operation: 'GET /refunds/{id}', traffic: 'no-traffic-observed', impact: 'not-reported', calls: null, fields: [], divergences: [], breaking: null, nonBreaking: null }
        ]
      }]
    });
    const { container } = setup({ trafficCounts });
    await waitFor(() => expect(container.querySelectorAll('#count-list tbody tr')).toHaveLength(2));
    expect(container.querySelector('#contract-coverage + #traffic-counts h3')?.textContent).toBe('ui.counts.title');
    expect(container.querySelector('#traffic-counts .intro')?.textContent).toBe('ui.counts.intro');
    const rows = [...container.querySelectorAll('#count-list tbody tr')];
    const observed = rows[0]!;
    const unobserved = rows[1]!;
    expect(observed.className).toBe('count observed');
    expect(observed.querySelector('td.api-cell .api-chip .api')?.textContent).toBe('Payments API 1.0.0');
    expect(observed.querySelector('code.operation')?.textContent).toBe('POST /refunds');
    expect(observed.querySelector('td.calls')?.textContent).toBe('ui.counts.calls.many');
    expect([...observed.querySelectorAll('td.fields li')].map(item => item.textContent)).toEqual(['ui.counts.field.many']);
    expect(observed.querySelector('td.divergences li.breaking .impact')?.textContent).toBe('ui.divergence.impact.breaking-clients');
    expect(observed.querySelector('td.totals')?.textContent).toBe('ui.counts.breaking.many');
    expect(unobserved.className).toBe('count unobserved');
    expect(unobserved.querySelector('td.calls')?.textContent).toBe('ui.counts.noTraffic');
    expect(container.querySelector('#traffic-counts p.muted')).toBeNull();
  });

  it('says that no contract has counts once they are read, and that none was summed yet', async () => {
    const { container } = setup();
    await waitFor(() => expect(container.querySelector('#traffic-counts p.muted')?.textContent).toBe('ui.counts.none'));
    expect(container.querySelector('#traffic-counts .intro')?.textContent).toBe('ui.counts.notSummed');
    expect(container.querySelector('#count-list')).toBeNull();
  });

  it('keeps one filter pressed and shows its divergences only', async () => {
    const { container } = setup();
    await waitFor(() => expect(container.querySelectorAll('#divergence-list tbody tr')).toHaveLength(3));
    fireEvent.click(screen.getByRole('button', { name: /^Breaking/ }));
    expect(container.querySelectorAll('#divergence-list tbody tr')).toHaveLength(1);
    expect(container.querySelector('#divergence-filters .filter[aria-pressed="true"]')?.textContent).toBe('Breaking 1');
  });

  it('opens the detail of an operation with the focus on its title, and goes back to the list', async () => {
    const { container } = setup();
    await waitFor(() => expect(container.querySelectorAll('#divergence-list tbody tr')).toHaveLength(3));
    fireEvent.click(container.querySelector('button[aria-label="Review POST /payments of Payments API 1.0.0"]')!);
    expect(container.querySelector('#divergence-list')).toBeNull();
    const detail = container.querySelector('section#divergence-detail')!;
    expect(container.querySelector('#divergences > header.heading')).toBeNull();
    expect(detail.querySelector('nav.crumbs')?.textContent).toBe('Contract vs traffic / Payments API 1.0.0');
    expect(document.activeElement).toBe(detail.querySelector('h2#divergence-detail-title'));
    expect(detail.querySelector('h2 .api-chip .api')?.textContent).toBe('Payments API 1.0.0');
    expect(detail.querySelector('h2 code.operation')?.textContent).toBe('POST /payments');
    expect(detail.querySelector('.detail-heading .impact.breaking')?.textContent).toBe('✕ Breaking');
    expect(detail.querySelectorAll('#field-level-differences.card table#field-differences tbody tr')).toHaveLength(2);
    expect(detail.querySelector('table#field-differences tbody tr td .field')?.textContent).toBe('request · customer.email');
    expect(detail.querySelectorAll('#declared-contract.card pre.code .line')).toHaveLength(2);
    expect(detail.querySelector('#declared-contract pre.code')?.textContent).toBe('request · customer.email: ui.divergence.declared.required, string (email)\n201 · header x-request-id: ui.divergence.declared.none');
    expect(detail.querySelectorAll('#observed-traffic.card pre.code .line')).toHaveLength(2);
    expect(detail.querySelector('#observed-traffic li[data-field="customer.email"] code.trace')?.getAttribute('title')).toBe('4bf92f3577b34da6a3ce929d0e0e4736');
    expect(detail.querySelector('#observed-traffic li[data-field="x-request-id"] .muted')?.textContent).toBe('ui.divergence.evidence.none');
    expect(detail.querySelector('#who-is-right h3')?.textContent).toBe('Who is right?');
    fireEvent.click(within(detail.querySelector('nav.crumbs') as HTMLElement).getByText('Contract vs traffic'));
    expect(container.querySelector('#divergence-detail')).toBeNull();
    expect(container.querySelector('#divergences > header.heading')).not.toBeNull();
    expect(container.querySelector('#divergence-list')).not.toBeNull();
  });

  it('proposes the Microcks test of an operation when the implementation looks wrong, and changes nothing', async () => {
    const { container } = setup();
    await waitFor(() => expect(container.querySelectorAll('#divergence-list tbody tr')).toHaveLength(3));
    fireEvent.click(container.querySelector('button[aria-label="Review GET /payments/{id} of Payments API 1.0.0"]')!);
    fireEvent.click(screen.getByLabelText('The implementation looks wrong', { exact: false }));
    fireEvent.click(screen.getByText('Propose the test'));
    await waitFor(() => expect(container.querySelector('#microcks-test')).not.toBeNull());
    expect(container.querySelector('#microcks-test h4')?.textContent).toBe('Microcks test of GET /payments/{id}');
    const link = container.querySelector('#microcks-test a')!;
    expect([link.getAttribute('href'), link.getAttribute('target'), link.getAttribute('rel')]).toEqual(['https://microcks.acme.test/#/tests', '_blank', 'noopener noreferrer']);
    expect(container.querySelector('#correction')).toBeNull();
  });
});
