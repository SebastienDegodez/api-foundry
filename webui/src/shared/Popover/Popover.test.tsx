import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Popover } from './Popover';

const opener = () => screen.getByRole('button', { name: 'Team' });
const panel = () => screen.queryByRole('group', { name: 'Team' });

afterEach(cleanup);

describe('Popover', () => {
  beforeEach(() => {
    render(
      <>
        <Popover id="team" className="team" name="Team" button="acme" renderPanel={close => <button type="button" onClick={close}>checkout</button>} />
        <button type="button">Elsewhere</button>
      </>
    );
  });

  it('opens from its button, which says whether it is open and what it opens', () => {
    expect([panel(), opener().getAttribute('aria-expanded')]).toEqual([null, 'false']);
    fireEvent.click(opener());
    expect(opener().getAttribute('aria-expanded')).toBe('true');
    expect(opener().getAttribute('aria-controls')).toBe(panel()!.id);
    fireEvent.click(opener());
    expect(panel()).toBeNull();
  });

  it('closes on Escape and gives the focus back to its button', () => {
    fireEvent.click(opener());
    act(() => screen.getByRole('button', { name: 'checkout' }).focus());
    fireEvent.keyDown(document, { key: 'a' });
    expect(panel()).not.toBeNull();
    fireEvent.keyDown(document, { key: 'Escape' });
    expect(panel()).toBeNull();
    expect(document.activeElement).toBe(opener());
  });

  it('closes when an entry leads elsewhere, on a press outside, and when the focus leaves', () => {
    fireEvent.click(opener());
    fireEvent.click(screen.getByRole('button', { name: 'checkout' }));
    expect(panel()).toBeNull();

    fireEvent.click(opener());
    fireEvent.pointerDown(screen.getByRole('button', { name: 'checkout' }));
    expect(panel()).not.toBeNull();
    fireEvent.pointerDown(document.body);
    expect(panel()).toBeNull();

    fireEvent.click(opener());
    act(() => screen.getByRole('button', { name: 'checkout' }).focus());
    expect(panel()).not.toBeNull();
    act(() => screen.getByRole('button', { name: 'Elsewhere' }).focus());
    expect(panel()).toBeNull();
    expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Elsewhere' }));
  });
});
