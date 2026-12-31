import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ScreenTabs } from './ScreenTabs';

const tabs = [
  { screen: 'generate', text: 'Générer', current: true, disabled: false, count: null },
  { screen: 'review', text: 'Revue', current: false, disabled: false, count: 7 }
];

afterEach(cleanup);

describe('ScreenTabs', () => {
  it('offers the screens gathered under the name of their entry, the one open current, what waits beside its name', () => {
    render(<ScreenTabs name="Exemples" tabs={tabs} onScreen={vi.fn()} />);
    const buttons = within(screen.getByRole('navigation', { name: 'Exemples' })).getAllByRole('button');
    expect(buttons.map(button => [button.textContent, button.getAttribute('aria-current')])).toEqual([['Générer', 'page'], ['Revue7', null]]);
  });

  it('opens the screen chosen, but not one that cannot open yet', () => {
    const onScreen = vi.fn();
    const { rerender } = render(<ScreenTabs name="Exemples" tabs={tabs} onScreen={onScreen} />);
    fireEvent.click(screen.getByRole('button', { name: /^Revue/ }));
    expect(onScreen).toHaveBeenCalledWith('review');
    rerender(<ScreenTabs name="Exemples" tabs={tabs.map(tab => ({ ...tab, disabled: true }))} onScreen={onScreen} />);
    fireEvent.click(screen.getByRole('button', { name: /^Revue/ }));
    expect(onScreen).toHaveBeenCalledTimes(1);
  });
});
