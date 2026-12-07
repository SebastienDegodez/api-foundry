import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { OverviewHeading } from './OverviewHeading';

describe('OverviewHeading', () => {
  it('runs the action pressed, the primary one styled as such', () => {
    const audit = vi.fn();
    const generate = vi.fn();
    render(<OverviewHeading tagline="Foundry proposes, you decide." actions={[
      { id: 'overview-audit', text: 'Audit contracts', primary: false, run: audit },
      { id: 'overview-generate', text: 'Generate examples', primary: true, run: generate }
    ]} />);
    fireEvent.click(screen.getByRole('button', { name: 'Audit contracts' }));
    expect(audit).toHaveBeenCalledOnce();
    expect(generate).not.toHaveBeenCalled();
    expect(screen.getByRole('button', { name: 'Generate examples' }).className).toBe('primary');
    expect(screen.getByText('Foundry proposes, you decide.').className).toBe('tagline');
  });

  it('shows the tagline alone without an action', () => {
    const { container } = render(<OverviewHeading tagline="Foundry proposes, you decide." actions={[]} />);
    expect(container.querySelector('.actions')).toBeNull();
  });
});
