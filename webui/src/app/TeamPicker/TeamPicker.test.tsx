import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { TeamPicker } from './TeamPicker';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const acme = { id: 'acme', text: 'Paiements · acme' };
const checkout = { id: 'checkout', text: 'checkout' };

afterEach(cleanup);

describe('TeamPicker', () => {
  it('names the team, and marks it among those of the person', () => {
    const onSpace = vi.fn();
    render(<TeamPicker label={label} spaces={[acme, checkout]} chosen="acme" onSpace={onSpace} />);
    fireEvent.click(screen.getByRole('button', { name: 'ui.top.team Paiements · acme' }));
    expect(screen.getByRole('button', { name: 'Paiements · acme' }).getAttribute('aria-current')).toBe('true');
    fireEvent.click(screen.getByRole('button', { name: 'Paiements · acme' }));
    expect(onSpace).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'ui.top.team Paiements · acme' }));
    fireEvent.click(screen.getByRole('button', { name: 'checkout' }));
    expect(onSpace).toHaveBeenCalledWith('checkout');
    expect(screen.queryByRole('button', { name: 'checkout' })).toBeNull();
  });

  it('leads to another team to join', () => {
    const onJoin = vi.fn();
    render(<TeamPicker label={label} spaces={[acme]} chosen="acme" onSpace={vi.fn()} onJoin={onJoin} />);
    fireEvent.click(screen.getByRole('button', { name: 'ui.top.team Paiements · acme' }));
    fireEvent.click(screen.getByRole('button', { name: 'ui.top.joinAnother' }));
    expect(onJoin).toHaveBeenCalledTimes(1);
  });

  it('is the name alone when there is nothing to choose, a dash until it is known', () => {
    const { rerender } = render(<TeamPicker label={label} spaces={[acme]} chosen="acme" onSpace={vi.fn()} />);
    expect(screen.getByText('Paiements · acme')).toBeTruthy();
    expect(screen.queryByRole('button')).toBeNull();
    rerender(<TeamPicker label={label} spaces={[]} chosen={undefined} onSpace={vi.fn()} />);
    expect(screen.getByText('—')).toBeTruthy();
  });
});
