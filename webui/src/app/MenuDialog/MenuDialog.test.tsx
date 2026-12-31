import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, beforeAll, expect, it } from 'vitest';
import { MenuDialog } from './MenuDialog';

// jsdom has no showModal: the window opens without making the page inert, which Playwright checks.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
  HTMLDialogElement.prototype.close = function close(this: HTMLDialogElement) { this.removeAttribute('open'); };
});

afterEach(cleanup);

it('opens the menu in a window named after it, which its button and an entry of the menu close', () => {
  render(<MenuDialog label={key => key} renderMenu={close => <button type="button" onClick={close}>Workflows</button>} />);
  const menu = () => screen.queryByRole('dialog', { name: 'ui.nav.menu' });
  for (const leaving of ['ui.nav.menu.close', 'Workflows']) {
    expect(menu()).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'ui.nav.menu' }));
    fireEvent.click(within(menu()!).getByRole('button', { name: leaving }));
  }
  expect(menu()).toBeNull();
});
