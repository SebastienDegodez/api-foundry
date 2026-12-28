import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The visibility of an API beside its name (#810, A5.2, principle 7), against the mock of e2e/foundry-api.yaml: acme-payments
// is internal, read by its owner team payments-team, who may change it; acme-orders is internal, read by another team. The
// scenarios are tests/Foundry.UnitTest/Visibility/api-visibility.feature and private-api.feature; Foundry keeps each
// decision, refuses anyone but the owner team and only an administrator makes an API public, so this journey checks that
// the page shows the level and its help as Foundry answers, sends the level chosen and shows the journal it answers. The
// mock is stateless and serves English labels only.
//
//   @AC-01 Scenario: S1_Avant toute décision, acme-payments est interne, et l'aide explique les trois niveaux
//   @AC-02 Scenario: S2_Inès rend acme-payments publique et le journal trace sa décision
//   @AC-03 Scenario: S8_Seule l'équipe propriétaire peut changer la visibilité depuis la page

const visibility = (page: Page) => page.locator('#api-visibility');
const help = (page: Page) => page.getByRole('region', { name: 'Who can read this API?' });

async function openPageOf(page: Page, name: string) {
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name, exact: true }).click();
  await expect(visibility(page).getByText('Visibility: Internal')).toBeVisible();
}

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('the visibility of an API', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_acme-payments est interne et l'aide explique qui peut la consulter, sans connexion ni personne ni agent (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openPageOf(page, 'acme-payments');
      const button = visibility(page).getByRole('button', { name: 'Who can read this API?' });
      await expect(button).toHaveAttribute('aria-expanded', 'false');
      await button.click();
      await expect(button).toHaveAttribute('aria-expanded', 'true');
      await expect(help(page).getByRole('listitem').first()).toHaveText(/^Public: everyone, freely, without signing in/);
      await expect(help(page).locator('[aria-current="true"]'))
        .toHaveText('Internal: every signed-in person of the company. Without signing in, neither a person nor an agent (LLM) can read it.');
      await expect(help(page).getByText('only an administrator of the instance', { exact: false })).toBeVisible();
      await page.screenshot({ path: `e2e-captures/visibility-help-${name}.png`, fullPage: false });
    });
  }

  test('S2_Inès rend acme-payments publique : le niveau et le journal suivent la réponse de Foundry', async ({ page }) => {
    await openPageOf(page, 'acme-payments');
    await visibility(page).getByRole('button', { name: 'Who can read this API?' }).click();
    const change = help(page).getByRole('button', { name: 'Change the visibility' });
    await expect(change).toBeDisabled();
    await help(page).getByLabel('New visibility').selectOption('public');
    const sent = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/api/portal/apis/acme-payments/visibility'));
    await change.click();
    expect((await sent).postDataJSON()).toEqual({ visibility: 'public' });
    await expect(visibility(page).getByText('Visibility: Public')).toBeVisible();
    await expect(help(page).getByRole('list', { name: 'Visibility journal' })).toHaveText('Inès · 2026-12-20 · visibility: internal → public');
    await page.screenshot({ path: 'e2e-captures/visibility-public-light.png', fullPage: false });
  });

  test('S8_une autre équipe lit la visibilité d’acme-orders sans pouvoir la changer', async ({ page }) => {
    await openPageOf(page, 'acme-orders');
    await visibility(page).getByRole('button', { name: 'Who can read this API?' }).click();
    await expect(help(page).getByRole('listitem')).toHaveCount(3);
    await expect(help(page).getByLabel('New visibility')).toHaveCount(0);
    await expect(help(page).getByRole('button', { name: 'Change the visibility' })).toHaveCount(0);
  });

  for (const { theme, name } of THEMES) {
    test(`Lucas, Contributeur, lit la visibilité ; la changer est désactivé, avec le droit qui lui manque (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.route('**/api/portal/apis/acme-payments/visibility', route =>
        route.fulfill({ json: { visibility: 'internal', team: null, missingRightIn: 'payments-team', decisions: [] } }));
      await openPageOf(page, 'acme-payments');
      await visibility(page).getByRole('button', { name: 'Who can read this API?' }).click();
      const why = 'The right « API: Manage » is missing in payments-team. An administrator can give it to you.';
      await expect(help(page).getByLabel('New visibility')).toBeDisabled();
      const change = help(page).getByRole('button', { name: 'Change the visibility' });
      await expect(change).toBeDisabled();
      await expect(change).toHaveAccessibleDescription(why);
      await page.screenshot({ path: `e2e-captures/visibility-missing-right-${name}.png`, fullPage: false });
    });
  }
});
