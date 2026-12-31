import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AccountMenu } from './AccountMenu';
import { HostAccountContext, type HostAccount } from './HostAccount';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const account = (changed: Partial<HostAccount> = {}): HostAccount => ({
  person: { name: 'Nadia Platform', signOut: vi.fn() },
  languages: [{ code: 'en', name: 'English' }, { code: 'fr', name: 'Français' }],
  dark: false,
  onLanguage: vi.fn(),
  onDark: vi.fn(),
  ...changed
});
const open = (given: HostAccount | null) => {
  render(<HostAccountContext value={given}><AccountMenu label={label} language="fr" membership="Member of payments-team" /></HostAccountContext>);
  const button = screen.queryByRole('button', { name: /^ui\.account/ });
  if (button) {
    fireEvent.click(button);
  }
  return button;
};
const pressed = (group: string) =>
  within(screen.getByRole('group', { name: group })).getAllByRole('button').map(choice => [choice.textContent, choice.getAttribute('aria-pressed')]);

afterEach(cleanup);

describe('AccountMenu', () => {
  it('shows the initials of the person, then their name and what they are here', () => {
    expect(open(account())!.textContent).toBe('NP');
    expect(screen.getByText('Nadia Platform')).toBeTruthy();
    expect(screen.getByText('Member of payments-team')).toBeTruthy();
  });

  it('offers each language under its own name, said in that language, the one read pressed', () => {
    const given = account();
    open(given);
    expect(pressed('ui.account.language')).toEqual([['English', 'false'], ['Français', 'true']]);
    expect(screen.getByRole('button', { name: 'English' }).lang).toBe('en');
    fireEvent.click(screen.getByRole('button', { name: 'English' }));
    expect(given.onLanguage).toHaveBeenCalledWith('en');
  });

  it('offers the light and the dark colours, the ones shown pressed', () => {
    const given = account({ dark: true });
    open(given);
    expect(pressed('ui.account.colours')).toEqual([['ui.account.colours.light', 'false'], ['ui.account.colours.dark', 'true']]);
    fireEvent.click(screen.getByRole('button', { name: 'ui.account.colours.light' }));
    fireEvent.click(screen.getByRole('button', { name: 'ui.account.colours.dark' }));
    expect(vi.mocked(given.onDark).mock.calls).toEqual([[false], [true]]);
  });

  it('keeps the choices without a person nor a sign-out where nobody signs in', () => {
    expect(open(account({ person: null }))!.getAttribute('aria-label')).toBe('ui.account');
    expect(screen.queryByRole('button', { name: 'ui.account.signOut' })).toBeNull();
    expect(screen.getByRole('group', { name: 'ui.account.colours' })).toBeTruthy();
  });

  it('is nothing inside a host page, which keeps language, colours and session', () => {
    expect(open(null)).toBeNull();
  });
});
