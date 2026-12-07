import { act, cleanup, fireEvent, render, renderHook } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { TrafficCoverage } from '../../shared/application/FoundryApi';
import { ContractCoverageView } from './ContractCoverageView';
import { useContractCoverageViewModel } from './useContractCoverageViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.coverage.traffic.proposeOf': 'Propose the addition of {0}',
  'ui.coverage.traffic.propose': 'Propose the addition',
  'ui.coverage.traffic.noTraffic': 'No traffic',
  'ui.coverage.traffic.toConfirm': 'To confirm',
  'ui.coverage.traffic.additionHint': 'Add it to the contract of {0}; Foundry writes nothing',
  'ui.coverage.traffic.more': '{0} more',
  'ui.coverage.traffic.none': 'Everything the traffic calls is documented',
  'ui.coverage.traffic.omitted.unmeasured.one': '{1}: {0} operation could not be measured',
  'ui.coverage.traffic.undocumented': '{0} called {1} times, not in the contract',
  'ui.coverage.traffic.impact.undocumented': 'Not documented'
};

const operation = (method: string, pattern: string, status = 'confirmed') => ({
  method, pattern, status, parameters: pattern.includes('{') ? ['id'] : [], calls: 5, response: '200', action: 'propose'
});
const coverage = (overrides: Partial<TrafficCoverage> = {}): TrafficCoverage => ({
  windowDays: 7, windowHours: 168, unreached: [],
  apis: [
    { apiName: 'Payments API', apiVersion: '1.0.0', source: 'microcks', calls: 20, unobserved: [{ operation: 'DELETE /payments/{id}', impact: 'non-breaking' }],
      undocumented: [operation('GET', '/payments/{id}/receipt', 'proposed'), operation('GET', '/payments/export')], parameters: [], omitted: [] },
    { apiName: 'Refunds API', apiVersion: '2.0.0', source: 'git', calls: 0, unobserved: [], undocumented: [], parameters: [], omitted: [] }],
  ...overrides
});

afterEach(cleanup);

describe('useContractCoverageViewModel', () => {
  it('lists every finding, the operations nobody called as quiet rows, and what is still to confirm', () => {
    const { result } = renderHook(() => useContractCoverageViewModel({ labels, coverage: coverage() }));
    expect(result.current.rows.map(row => [row.kind, row.api, row.operationParts.join('|'), row.impact.quiet, row.status])).toEqual([
      ['undocumented', 'Payments API 1.0.0', 'GET |payments|{id}|receipt', false, 'To confirm'],
      ['undocumented', 'Payments API 1.0.0', 'GET |payments|export', false, ''],
      ['unobserved', 'Payments API 1.0.0', 'DELETE |payments|{id}', true, 'No traffic'],
      ['silent', 'Refunds API 2.0.0', '', true, 'No traffic']]);
    expect(result.current.rows[2]?.propose).toBeNull();
    expect(result.current.empty).toBeNull();
  });

  it('proposes the addition of one operation at a time, and closes it again', () => {
    const { result } = renderHook(() => useContractCoverageViewModel({ labels, coverage: coverage() }));
    act(() => result.current.rows[0]!.propose!.run());
    expect(result.current.rows[0]?.propose?.expanded).toBe(true);
    expect(result.current.rows[0]?.addition?.snippet).toBe(
      'paths:\n  "/payments/{id}/receipt":\n    get:\n      parameters:\n        - name: "id"\n          in: path\n          required: true\n          schema:\n            type: string\n      responses:\n        "200":\n          description: Observed response');
    expect(result.current.rows[0]?.addition?.hint).toBe('Add it to the contract of Payments API 1.0.0; Foundry writes nothing');
    act(() => result.current.rows[1]!.propose!.run());
    expect(result.current.rows.map(row => row.addition !== null)).toEqual([false, true, false, false]);
    act(() => result.current.rows[1]!.propose!.run());
    expect(result.current.rows.map(row => row.addition)).toEqual([null, null, null, null]);
  });

  it('closes the proposal when its operation is no more in the coverage', () => {
    const { result, rerender } = renderHook((props: { coverage: TrafficCoverage }) => useContractCoverageViewModel({ labels, ...props }), { initialProps: { coverage: coverage() } });
    act(() => result.current.rows[0]!.propose!.run());
    rerender({ coverage: coverage({ apis: [{ ...coverage().apis[0]!, undocumented: [operation('GET', '/payments/export')] }] }) });
    expect(result.current.rows.map(row => row.addition)).toEqual([null, null]);
  });

  it('writes the empty sentence only once the coverage is read, and none while it is not', () => {
    expect(renderHook(() => useContractCoverageViewModel({ labels, coverage: null })).result.current.empty).toBeNull();
    const clean = renderHook(() => useContractCoverageViewModel({ labels, coverage: coverage({ apis: [] }) }));
    expect(clean.result.current.empty).toBe('Everything the traffic calls is documented');
  });

  it('counts what the contracts left out and says which could not be measured', () => {
    const { result } = renderHook(() => useContractCoverageViewModel({
      labels, coverage: coverage({ apis: [{ ...coverage().apis[0]!, omitted: [{ kind: 'unmeasured', count: 1 }] }] })
    }));
    expect(result.current.omitted).toEqual([{ key: 'Payments API 1.0.0 unmeasured', text: 'Payments API 1.0.0: 1 operation could not be measured' }]);
    expect(result.current.rows).toEqual([]);
    expect(result.current.empty).toBeNull();
  });
});

describe('ContractCoverageView', () => {
  function Screen() {
    return <ContractCoverageView viewModel={useContractCoverageViewModel({ labels, coverage: coverage() })} />;
  }

  it('writes the table with the classes of the Svelte component and puts the focus on the snippet it opens', () => {
    const { container } = render(<Screen />);
    expect([...container.querySelectorAll('thead th')].map(th => th.textContent)).toEqual([
      'ui.overview.column.api', 'ui.overview.column.operation', 'ui.overview.column.finding', 'ui.overview.column.impact', 'ui.coverage.traffic.status', 'Propose the addition']);
    const rows = container.querySelectorAll('tbody tr');
    expect([...rows].map(row => row.getAttribute('data-kind'))).toEqual(['undocumented', 'undocumented', 'unobserved', 'silent']);
    expect(rows[0]?.querySelector('.api')?.textContent).toBe('Payments API 1.0.0');
    expect(rows[0]?.querySelector('code.operation wbr')).not.toBeNull();
    expect(rows[2]?.querySelector('.impact.quiet')).not.toBeNull();
    const button = container.querySelector('button.link[aria-label="Propose the addition of GET /payments/export"]')!;
    expect(button.getAttribute('aria-expanded')).toBe('false');
    fireEvent.click(button);
    expect(button.getAttribute('aria-expanded')).toBe('true');
    const snippet = container.querySelector('tr.addition pre#addition-snippet') as HTMLElement;
    expect(snippet.getAttribute('tabindex')).toBe('-1');
    expect(document.activeElement).toBe(snippet);
    expect(container.querySelector('tr.addition td')?.getAttribute('colspan')).toBe('6');
    expect(container.querySelector('tr.addition p.hint')?.textContent).toContain('Foundry writes nothing');
  });
});
