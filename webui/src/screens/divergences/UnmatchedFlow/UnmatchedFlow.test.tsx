import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { UnmatchedFlow, type UnmatchedFlowProps } from './UnmatchedFlow';

afterEach(cleanup);

const aFlow = (panel: Partial<NonNullable<UnmatchedFlowProps['flow']['panel']>> = {}): UnmatchedFlowProps['flow'] => ({
  key: 'acme-ledger-svc',
  service: 'acme-ledger-svc',
  unknownApi: null,
  host: 'ledger.acme.test',
  exchanges: 12,
  mapping: { expanded: true, ariaLabel: 'Add a mapping for acme-ledger-svc', disabled: false, text: 'Add a mapping', toggle: vi.fn() },
  panel: {
    label: 'Mapping for acme-ledger-svc',
    value: 0,
    options: [{ key: 'Payments 1.0.0', text: 'Payments 1.0.0' }, { key: 'Ledger 2.0.0', text: 'Ledger 2.0.0' }],
    choose: vi.fn(),
    snippet: 'traffic:',
    snippetNode: () => undefined,
    hint: 'Add it to the team folder',
    ...panel
  }
});

const inTable = (flow: UnmatchedFlowProps['flow']) => render(<table><tbody><UnmatchedFlow flow={flow} /></tbody></table>);

describe('UnmatchedFlow', () => {
  it('chooses the API by its index in the list', () => {
    const choose = vi.fn();
    inTable(aFlow({ choose }));
    fireEvent.change(screen.getByLabelText('Mapping for acme-ledger-svc'), { target: { value: '1' } });
    expect(choose).toHaveBeenCalledWith(1);
  });

  it('opens and closes the mapping from its button', () => {
    const flow = aFlow();
    inTable(flow);
    fireEvent.click(screen.getByRole('button', { name: 'Add a mapping for acme-ledger-svc' }));
    expect(flow.mapping.toggle).toHaveBeenCalledOnce();
  });
});
