import { render } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { ApiChip } from './ApiChip';

describe('ApiChip', () => {
  it('shows the protocol badge, then the name of the API', () => {
    const { container } = render(<ApiChip name="Payments API 1.0.0" />);
    expect(container.querySelector('.api-chip .protocol')?.textContent).toBe('REST');
    expect(container.querySelector('.api-chip .api')?.textContent).toBe('Payments API 1.0.0');
  });

  it('shows the word of the events in the badge of an Events API', () => {
    const { container } = render(<ApiChip name="orders-events 1.0.0" events="Events" />);
    expect(container.querySelector('.api-chip .protocol.event')?.textContent).toBe('Events');
  });
});
