import { cleanup, render } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { SecondarySources } from './SecondarySources';

afterEach(cleanup);

const label = (key: string) => key;
const row = { key: 'Order API 1.3', api: 'Order API 1.3', secondary: 'git · payments/order-api/openapi.yaml', against: 'against Microcks · Order API-1.3.yaml', comparison: { kind: 'differs', text: '2 operations' } };

describe('SecondarySources', () => {
  it('writes one row per contract: its API, its secondary source against its primary, and how they differ', () => {
    const { container } = render(<SecondarySources label={label} secondaries={{ rows: [row], none: false }} />);
    expect([...container.querySelectorAll('thead th')].map(cell => cell.textContent)).toEqual(['ui.divergences.api', 'ui.flows.secondary', 'ui.divergences.secondary.differs']);
    const line = container.querySelector('tbody tr[data-api="Order API 1.3"]')!;
    expect(line.querySelector('th[scope="row"] .api-chip .api')?.textContent).toBe('Order API 1.3');
    expect(line.querySelector('code.source')?.textContent).toBe('git · payments/order-api/openapi.yaml');
    expect(line.querySelector('.against')?.textContent).toBe('against Microcks · Order API-1.3.yaml');
    expect(line.querySelector('td.comparison.differs')?.textContent).toBe('2 operations');
  });

  it('writes no table when no contract has a secondary source, only the sentence that says so', () => {
    const { container } = render(<SecondarySources label={label} secondaries={{ rows: [], none: true }} />);
    expect(container.querySelector('table')).toBeNull();
    expect(container.querySelector('p.muted')?.textContent).toBe('ui.divergences.secondary.none');
  });
});
