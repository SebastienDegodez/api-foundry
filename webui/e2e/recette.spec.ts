import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The recette address of an API on its page (FR-502, #588), against the mock of e2e/foundry-api.yaml: acme-payments has none
// and is read by its owner team payments-team, who may declare it; acme-orders has one, read by another team. The scenarios
// are tests/Foundry.UnitTest/Recette/recette-address.feature; Foundry keeps each decision, checks the address and refuses
// anyone but the owner team, so this journey checks that the page shows what Foundry answers and sends what the team types.
// The mock is stateless and serves English labels only.
//
//   @recette-address @AC-01 Scenario: S1_Inès déclare l'adresse de recette d'acme-payments et la page la montre
//   @recette-address @AC-01 Scenario: S2_Inès retire l'adresse, et le journal garde ses décisions
//   @recette-address @AC-01 Scenario: S3_Une autre équipe lit l'adresse d'acme-orders sans pouvoir la changer
//   @recette-address @AC-01 Scenario: S4_L'adresse d'une équipe qui ne possède plus l'API ne sert plus, et la page le dit

const DECLARED = 'https://recette.acme-payments.example/v2';
const recette = (page: Page) => page.getByRole('region', { name: 'Recette' });

async function openPageOf(page: Page, name: string) {
  await page.goto('/#catalogue');
  await page.getByTitle(`Operations of ${name}`, { exact: true }).click();
  await expect(recette(page)).toBeVisible();
}

test.describe('the recette address of an API', () => {
  for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
    test(`S1_Inès déclare l'adresse de recette d'acme-payments au clavier et la page la montre (${name})`, async ({ page }) => {
      await page.setViewportSize({ width: 1440, height: 1200 });
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openPageOf(page, 'acme-payments');
      await expect(recette(page).getByText('No recette declared', { exact: false })).toBeVisible();
      await expect(recette(page).getByText('Foundry never calls this address', { exact: false })).toBeVisible();
      await expect(recette(page).getByRole('button', { name: 'Withdraw the address' })).toHaveCount(0);

      await recette(page).getByLabel('Recette address').focus();
      await page.keyboard.type(DECLARED);
      const sent = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/api/portal/apis/acme-payments/recette'));
      await page.keyboard.press('Enter');
      expect((await sent).postDataJSON()).toEqual({ address: DECLARED });

      await expect(recette(page).getByText(DECLARED, { exact: true })).toBeVisible();
      await expect(recette(page).getByText('foundry call acme-payments … --target recette', { exact: true })).toBeVisible();
      await expect(recette(page).getByText('FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS', { exact: false })).toBeVisible();
      await expect(recette(page).getByRole('list', { name: 'Recette address journal' })).toHaveText(`Inès · 2026-12-20 · none → ${DECLARED}`);
      await expect(recette(page).getByRole('status')).toHaveText('Recette address saved');
      await page.screenshot({ path: `e2e-captures/recette-${name}.png`, fullPage: false });
    });
  }

  test('S2_Inès retire l’adresse : la page redit qu’aucune recette n’est déclarée', async ({ page }) => {
    await openPageOf(page, 'acme-payments');
    await recette(page).getByLabel('Recette address').fill(DECLARED);
    await recette(page).getByRole('button', { name: 'Save the address' }).click();
    await recette(page).getByRole('button', { name: 'Withdraw the address' }).click();
    await expect(recette(page).getByText('No recette declared', { exact: false })).toBeVisible();
    await expect(recette(page).getByRole('list', { name: 'Recette address journal' }).getByRole('listitem').first()).toHaveText(`Inès · 2026-12-20 · ${DECLARED} → none`);
    await expect(recette(page).getByRole('status')).toHaveText('Recette address withdrawn');
  });

  test('S4_l’API a changé de propriétaire : l’adresse de l’ancienne équipe ne sert plus, et la page le dit', async ({ page }) => {
    // The mock keeps one reading per API: the one of an API that changed owner is answered here.
    await page.route('**/api/portal/apis/acme-payments/recette', route => route.fulfill({ json: {
      address: null, team: 'payments-team', lapsed: 'billing-team',
      decisions: [{ person: 'Omar', team: 'billing-team', at: '2026-12-18T09:00:00Z', from: null, to: DECLARED }]
    } }));
    await openPageOf(page, 'acme-payments');
    await expect(recette(page).getByText('The address billing-team declared is no longer used', { exact: false })).toBeVisible();
    await expect(recette(page).getByText('foundry call acme-payments', { exact: false })).toHaveCount(0);
    await expect(recette(page).getByRole('textbox', { name: 'Recette address' })).toHaveValue('');
  });

  test('S3_une autre équipe lit l’adresse d’acme-orders sans pouvoir la changer', async ({ page }) => {
    await openPageOf(page, 'acme-orders');
    await expect(recette(page).getByText('https://recette.acme-orders.example', { exact: true })).toBeVisible();
    await expect(recette(page).getByRole('textbox')).toHaveCount(0);
    await expect(recette(page).getByRole('button')).toHaveCount(0);
  });
});
