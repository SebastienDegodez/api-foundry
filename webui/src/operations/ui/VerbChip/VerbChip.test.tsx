import { cleanup, render } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { VerbChip } from './VerbChip';

afterEach(cleanup);

describe('VerbChip', () => {
  it('writes the verb in a chip named by its colour, and nothing without verb', () => {
    const { container, rerender } = render(<VerbChip verb="DELETE" />);
    expect([container.firstElementChild?.className, container.textContent]).toEqual(['verb delete', 'DELETE']);
    rerender(<VerbChip verb={null} />);
    expect(container.innerHTML).toBe('');
  });
});
