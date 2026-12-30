import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { TrafficCoverageScreen } from './TrafficCoverageScreen';

const labels = {
  'ui.divergences.intro': 'Where the traffic parts from the contracts',
  'ui.divergences.unmatched': 'Unmatched traffic',
  'ui.divergences.unmatched.none': 'Every flow is claimed',
  'ui.divergences.secondary': 'Secondary sources',
  'ui.divergences.secondary.none': 'No secondary source',
  'ui.divergences.compare': 'Run comparison now',
  'ui.coverage.traffic.title': 'Contract coverage'
};

afterEach(cleanup);

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onCompare = vi.fn();
  const view = render(<TrafficCoverageScreen api={fakeFoundryApi(overrides)} labels={labels} onRefusal={() => {}} onCompare={onCompare} />);
  return { ...view, onCompare };
}

describe('TrafficCoverageScreen', () => {
  it('writes each zone under its heading, and compares again on demand', async () => {
    const { onCompare } = setup();
    for (const [zone, said] of [['Secondary sources', 'No secondary source'], ['Unmatched traffic', 'Every flow is claimed']] as const) {
      expect(await within(screen.getByRole('region', { name: zone })).findByText(said)).toBeTruthy();
    }
    expect(screen.getAllByRole('heading', { level: 3 }).map(heading => heading.textContent)).toEqual(['Contract coverage', 'ui.counts.title', 'Secondary sources', 'Unmatched traffic']);
    const compare = screen.getByRole('button', { name: 'Run comparison now' });
    await waitFor(() => expect(compare).toHaveProperty('disabled', false));
    fireEvent.click(compare);
    expect(onCompare).toHaveBeenCalledTimes(1);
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
});
