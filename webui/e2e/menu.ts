import type { Page } from '@playwright/test';

// The menu of the team, on the left of every page, and the tabs of the screens an entry of it gathers.

// Under which entry each screen gathered in tabs is reached.
const GATHERED: Record<string, string> = { Generate: 'Examples', Review: 'Examples', General: 'Settings', Sources: 'Settings', Context: 'Settings', Rights: 'Settings' };

export const menu = (page: Page) => page.getByRole('navigation', { name: 'Screens' });
// An entry may end with the figure of what waits there.
const named = (name: string) => new RegExp(`^${name}\\s*\\d*$`);

// The entry of the menu, or the tab under it, that opens a screen.
export const entryOf = (page: Page, screen: string) => {
  const gathering = GATHERED[screen];
  const navigation = gathering ? page.getByRole('main').getByRole('navigation', { name: gathering, exact: true }) : menu(page);
  return navigation.getByRole('button', { name: named(screen) });
};

export const openScreen = async (page: Page, screen: string) => {
  const gathering = GATHERED[screen];
  if (gathering) {
    await menu(page).getByRole('button', { name: named(gathering) }).click();
  }
  await entryOf(page, screen).click();
};
