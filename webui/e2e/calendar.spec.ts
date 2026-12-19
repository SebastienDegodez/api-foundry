import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « Calendrier » panel of an API (EP-003-S10, #562, NFR-03), under its « Changements » page, against the Microcks mock
// of e2e/foundry-api.yaml: for payments-team, acme-payments v3.0.0 proposed by the pull request n°42 is not yet on the
// mock, v2.4.1 is served until 2027-07-31 as payments-team moved it on 2027-03-02, verified that day at 09:00. The
// scenarios are tests/Foundry.UnitTest/ReleaseCalendar/release-calendar.feature; Foundry dates the availability, keeps
// each announcement and refuses anyone but the owner team, so this journey checks that the page shows the panel as
// Foundry answers it, sends the day chosen, and gives the date field to the owner team only. The mock is stateless: the
// panel of a consuming team and the panel opened later, Microcks stopped, are Foundry's answer rewritten in the browser.
// The clock of the page is fixed on 2027-03-02 at 10:00 UTC, so that the days of the mock stay ahead of it. It serves
// English labels only.
//
//   @AC-03 Scenario: S1_Inès déplace la date de fin de service de v2.4.1 : le panneau montre la date, quand et par qui
//   @AC-04 Scenario: S2_Karim ne peut pas modifier la date de fin de service d'une API de payments-team
//   @AC-01 Scenario: S3_La nouvelle version importée dans Microcks est disponible sur le mock depuis sa date
//   @AC-02 Scenario: S4_La version proposée absente de Microcks n'est pas encore disponible sur le mock (checked in S1)
//   @AC-05 Scenario: S5_Microcks arrêté au-delà du seuil : le panneau garde ses dates et se dit ancien

const calendar = (page: Page) => page.locator('#api-calendar');
const NOW = new Date('2027-03-02T10:00:00Z');

async function openChangesOfPayments(page: Page) {
  await page.clock.setFixedTime(NOW);
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name: 'acme-payments', exact: true }).click();
  await expect(page.locator('#changes article.comparison h3')).toHaveText('v2.4.1 → v3.0.0');
  await expect(calendar(page).locator('h2')).toHaveText('Calendar');
}

// Foundry's answer for another person, or later: the same panel, rewritten.
const answered = (page: Page, rewrite: Record<string, unknown>) =>
  page.route('**/api/portal/apis/acme-payments/calendar', async route => {
    const response = await route.fetch();
    await route.fulfill({ response, json: { ...(await response.json()), ...rewrite } });
  });

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('the calendar of a new version', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_payments-team lit le calendrier de acme-payments et y trouve la date à déplacer (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openChangesOfPayments(page);

      await expect(calendar(page).locator('.verified')).toHaveText('verified on 2027-03-02 at 09:00');
      await expect(calendar(page).locator('.availability dd')).toHaveText('v3.0.0 not yet available on the mock');
      await expect(calendar(page).locator('.service-end dd')).toHaveText('v2.4.1 served until 2027-07-31changed on 2027-03-02 by payments-team');
      await expect(calendar(page).getByLabel('Served until')).toHaveValue('2027-07-31');
      await expect(calendar(page).getByLabel('Served until')).toHaveAttribute('min', '2027-03-02');
      await expect(calendar(page).locator('.owner')).toHaveText('Only payments-team sets this date; the consuming teams read it here.');
      await calendar(page).scrollIntoViewIfNeeded();
      await page.screenshot({ path: `e2e-captures/calendar-${name}.png`, fullPage: true });
    });
  }

  test('S1_Inès déplace la date de fin de service de v2.4.1 au 2027-08-31 : le panneau montre la date, quand et par qui (AC-03)', async ({ page }) => {
    await openChangesOfPayments(page);
    const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/apis/acme-payments/calendar/service-end'));
    const save = calendar(page).getByRole('button', { name: 'Save the date' });

    await expect(save).toBeDisabled();
    await calendar(page).getByLabel('Served until').fill('2027-08-31');
    await save.click();

    expect((await sent).postDataJSON()).toEqual({ version: '2.4.1', servedUntil: '2027-08-31' });
    await expect(calendar(page).locator('.service-end dd')).toHaveText('v2.4.1 served until 2027-08-31changed on 2027-03-02 by payments-team');
    await expect(save).toBeDisabled();
  });

  test('S2_Karim, de checkout-team, lit le calendrier sans pouvoir modifier la date (AC-04)', async ({ page }) => {
    await answered(page, { team: null });
    await openChangesOfPayments(page);

    await expect(calendar(page).locator('.service-end dd')).toHaveText('v2.4.1 served until 2027-07-31changed on 2027-03-02 by payments-team');
    await expect(calendar(page).locator('input, button')).toHaveCount(0);
  });

  test('S3_v3.0.0 importée dans Microcks le 2027-01-12 est disponible sur le mock depuis ce jour (AC-01)', async ({ page }) => {
    await answered(page, { newVersion: { version: '3.0.0', availableSince: '2027-01-12T10:50:00Z' } });
    await openChangesOfPayments(page);

    await expect(calendar(page).locator('.availability.available dd')).toHaveText('v3.0.0 available on the mock since 2027-01-12');
  });

  test('S5_Microcks arrêté depuis 8 jours : le panneau garde la disponibilité et sa date de vérification, et se dit ancien (AC-05)', async ({ page }) => {
    await answered(page, { newVersion: { version: '3.0.0', availableSince: '2027-01-12T10:50:00Z' }, verifiedAt: '2027-01-12T10:50:00Z', stale: true });
    await openChangesOfPayments(page);

    await expect(calendar(page).locator('.availability dd')).toHaveText('v3.0.0 available on the mock since 2027-01-12');
    await expect(calendar(page).locator('.verified')).toHaveText('verified on 2027-01-12 at 10:50 · stale');
    await expect(calendar(page).locator('.verified .stale')).toHaveText('stale');
  });
});
