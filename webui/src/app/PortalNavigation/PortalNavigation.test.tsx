import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { PortalNavigation } from './PortalNavigation';

const label = (key: string) => ({ 'ui.nav.portal': 'Portail' } as Record<string, string>)[key] ?? key;
const entries = [
  { screen: 'catalogue', text: 'Catalogue', current: true },
  { screen: 'changes', text: 'Changements', current: false }
];

afterEach(cleanup);

describe('PortalNavigation', () => {
  it('names the portal, then offers its entries, the one of the page open current', () => {
    const { container } = render(<PortalNavigation label={label} entries={entries} onEntry={() => {}} />);
    expect(container.querySelector('.portal-name')?.textContent).toBe('Portail');
    const nav = screen.getByRole('navigation', { name: 'Portail' });
    const buttons = within(nav).getAllByRole('button');
    expect(buttons.map(button => button.textContent)).toEqual(['Catalogue', 'Changements']);
    expect(buttons.map(button => button.getAttribute('aria-current'))).toEqual(['page', null]);
  });

  it('opens the page of the entry chosen', () => {
    const onEntry = vi.fn();
    render(<PortalNavigation label={label} entries={entries} onEntry={onEntry} />);
    fireEvent.click(screen.getByRole('button', { name: 'Changements' }));
    expect(onEntry).toHaveBeenCalledWith('changes');
  });
});
