import { expect, type Locator, type Page } from '@playwright/test';

// The gestures of the top bar, the same on every page: the account of the person at its end, which holds the tutorial, the
// language, the colours and the sign-out, and the team they work in on its left.

export const accountButton = (page: Page) => page.getByRole('button', { name: /^My account/ });
export const accountMenu = (page: Page) => page.getByRole('group', { name: /^My account/ });

export const openAccount = async (page: Page): Promise<Locator> => {
  await accountButton(page).click();
  await expect(accountMenu(page)).toBeVisible();
  return accountMenu(page);
};

const choose = async (page: Page, name: string) => {
  await (await openAccount(page)).getByRole('button', { name, exact: true }).click();
  await page.keyboard.press('Escape');
  await expect(accountMenu(page)).toHaveCount(0);
};

export const inDarkColours = (page: Page) => choose(page, 'Dark');
export const inLightColours = (page: Page) => choose(page, 'Light');
export const inLanguage = (page: Page, name: 'English' | 'Français') => choose(page, name);

export const openTutorial = async (page: Page) =>
  (await openAccount(page)).getByRole('button', { name: 'Tutorial', exact: true }).click();

// The page of what an agent can do, from « Connect an agent » of the bar.
export const openAgents = async (page: Page) => {
  await page.getByRole('navigation', { name: 'Company' }).getByRole('button', { name: 'Connect an agent' }).click();
  await page.getByRole('button', { name: 'See what the agent can do' }).click();
};

export const teamButton = (page: Page) => page.getByRole('button', { name: /^Team: / });

export const teamsOffered = async (page: Page) => {
  await teamButton(page).click();
  const offered = await page.getByRole('group', { name: /^Team: / }).getByRole('button').allTextContents();
  await page.keyboard.press('Escape');
  return offered;
};

export const chooseTeam = async (page: Page, name: string) => {
  await teamButton(page).click();
  await page.getByRole('group', { name: /^Team: / }).getByRole('button', { name, exact: true }).click();
};
