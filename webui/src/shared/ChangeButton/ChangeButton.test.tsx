import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { ChangeButton, ReadOnlyReason } from './ChangeButton';

afterEach(cleanup);
const button = () => screen.getByRole('button', { name: 'Approve' });

describe('the button of a change', () => {
  it('is a button like any other for a person who may change the space', () => {
    render(<ChangeButton className="primary" aria-describedby="hint">Approve</ChangeButton>);
    expect([button().getAttribute('type'), button().className, button().getAttribute('aria-describedby')]).toEqual(['button', 'primary', 'hint']);
    expect(button()).toHaveProperty('disabled', false);
  });

  it('stays disabled when the screen disables it', () => {
    render(<ChangeButton type="submit" disabled>Approve</ChangeButton>);
    expect(button()).toHaveProperty('disabled', true);
    expect(button().getAttribute('type')).toBe('submit');
  });

  it('is disabled for a reader, described by the reason in place of its own hint', () => {
    render(<ReadOnlyReason value="why"><p id="why">Reader of payments-team</p><ChangeButton aria-describedby="hint">Approve</ChangeButton></ReadOnlyReason>);
    expect(button()).toHaveProperty('disabled', true);
    expect(button().getAttribute('aria-describedby')).toBe('why');
  });
});
