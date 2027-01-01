import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours, inLanguage, openAccount } from './topBar';
import { entryOf, openScreen } from './menu';

const waitingOf = (page: Page) => page.getByRole('region', { name: /findings to handle$/ });
const chosenType = (page: Page) => page.getByRole('group', { name: 'Type of finding' }).getByRole('button', { pressed: true });

// A team whose contracts were audited, with nothing left to handle, to review or to decide.
async function nothingWaits(page: Page) {
  const answer = (address: string, change: (body: Record<string, unknown>) => unknown) => page.route(address, async route => {
    const response = await route.fetch();
    await route.fulfill({ response, json: change(await response.json() as Record<string, unknown>) });
  });
  await answer('**/api/audits*', body => ({ ...body, types: [] }));
  await answer('**/api/agent-findings*', body => ({ ...body, findings: [] }));
  await answer('**/api/traffic/divergences', body => ({ ...body, apis: [] }));
  await answer('**/api/proposals/open', body => ({ ...body, pendingItems: 0 }));
  await answer('**/api/proposed-contracts', () => ({ contracts: [] }));
  await answer('**/api/contract-evolutions*', () => ({ evolutions: [] }));
}

test.describe('standalone Overview', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  // #1165: Inès, owner of contracts, begins with what waits for her team.
  test('AC-01 says how many findings wait, by type, with one main action', async ({ page }) => {
    await page.goto('/#overview');
    const waiting = waitingOf(page);
    await expect(page.getByRole('heading', { level: 2, name: 'Overview' })).toBeVisible();
    await expect(waiting.getByRole('heading', { name: '11 findings to handle' })).toBeVisible();
    await expect(waiting.getByRole('list', { name: 'Findings by type' }).getByRole('button')).toHaveText(['Security 1', 'Design 3', 'Agents 3', 'Traffic 4']);
    await expect(waiting.getByText(/examples to review/)).toBeVisible();
    await expect(page.getByRole('region', { name: 'Overview', exact: true }).locator('button.primary')).toHaveText(['See the findings']);
    await waiting.getByRole('button', { name: 'See the findings' }).click();
    await expect(entryOf(page, 'Quality')).toHaveAttribute('aria-current', 'page');
    await expect(chosenType(page)).toHaveText('All 11');
  });

  test('AC-02 opens « Quality » filtered on the type chosen, from the keyboard', async ({ page }) => {
    await page.goto('/#overview');
    await waitingOf(page).getByRole('button', { name: 'Agents 3' }).focus();
    await page.keyboard.press('Enter');
    await expect(page.getByRole('heading', { level: 2, name: 'Quality' })).toBeVisible();
    await expect(chosenType(page)).toHaveText('Agents 3');
    // The type leads there once: the entry of the menu opens every finding.
    await openScreen(page, 'Overview');
    await openScreen(page, 'Quality');
    await expect(chosenType(page)).toHaveText('All 11');
  });

  test('places the deliveries beside what waits, without an empty space on a computer', async ({ page }) => {
    await page.goto('/#overview');
    await expect(waitingOf(page)).toBeVisible();
    const waiting = (await waitingOf(page).boundingBox())!;
    const deliveries = (await page.getByRole('region', { name: 'Deliveries' }).boundingBox())!;
    expect(Math.abs(deliveries.y - waiting.y)).toBeLessThanOrEqual(1);
    expect(deliveries.x - (waiting.x + waiting.width)).toBeLessThanOrEqual(24);
  });

  test('AC-03 says in one sentence that nothing waits', async ({ page }) => {
    await nothingWaits(page);
    await page.goto('/#overview');
    const waiting = page.getByRole('region', { name: 'Nothing is waiting: no finding to handle, no example to review.' });
    await expect(waiting).toBeVisible();
    await expect(waiting.getByRole('button')).toHaveCount(0);
  });

  for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
    for (const [device, width] of [['desktop', 1440], ['phone', 390]] as const) {
      test(`is legible and passes the RGAA check in ${theme}, on a ${device}, and never scrolls sideways`, async ({ page }) => {
        await page.emulateMedia({ colorScheme: theme });
        await page.setViewportSize({ width, height: 900 });
        // The widest page: with the coverage of a proposal.
        await page.goto('/?proposal=prop-0042#overview');
        await page.evaluate(() => { window.location.hash = ''; });
        if (device === 'phone') {
          await page.getByRole('button', { name: 'Menu', exact: true }).click();
          await page.getByRole('dialog').getByRole('button', { name: 'Overview' }).click();
        } else {
          await openScreen(page, 'Overview');
        }
        await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
        await expect(waitingOf(page)).toBeVisible();
        await expect(page.locator('#coverage-summary')).toBeVisible();
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
        await page.screenshot({ path: `e2e-captures/overview-${device}-${theme}.png`, fullPage: true });
      });
    }
  }

  test('shows the deliveries and the decision log served by the contract', async ({ page }) => {
    await page.goto('/#overview');
    const overview = page.getByRole('region', { name: 'Overview', exact: true });
    await expect(overview).toBeVisible();
    const pullRequests = page.locator('#delivered-pull-requests li');
    await expect(pullRequests).toHaveCount(3);
    await expect(pullRequests.first()).toContainText('Merged automatically');
    await expect(page.getByRole('link', { name: 'acme-payments-examples-0041.zip' })).toBeVisible();

    const log = page.locator('#decision-log');
    await expect(log.getByText('auto-merged the pull request of 201 created')).toBeVisible();
    await expect(log.getByText('opened the pull request of 201 created')).toBeVisible();
    await expect(log.locator('ul.log li')).toHaveCount(4);
    await expect(page.locator('#team-rule')).toContainText('auto-accepted 1 examples');
    await expect(page.locator('#team-rule')).toContainText('on for this space');
    await expect(page.locator('#merge-rule')).toContainText('auto-merged 1 pull requests');
    await expect(page.locator('#merge-rule')).toContainText('auto-merge on for this space');
  });

  // The FR wording is not checked here: the mock serves English labels only (see the language switch below); the
  // Gherkin scenarios and the view model test cover it. AC-05 (no value on the page) is not checked here either: the
  // mock serves no value, so the page could not show one; S2 and DeliveredExamplesApiTest prove it on the server.
  test('shows the delivered examples journal of the team space, delivered only once merged (FR-104)', async ({ page }) => {
    await page.goto('/#overview');
    const journal = page.getByRole('region', { name: 'Delivered examples', exact: true });
    const entries = journal.locator('#delivered-examples li');
    await expect(entries).toHaveCount(4);
    await expect(entries.nth(0)).toHaveText(
      'acme-payments · 2.3.0 · POST /refunds · remboursement-partiel-25-eur · boundary values · provenance: test traffic · reviewed by Inès · 2026-12-15 · PR 497 · PR open · not yet imported into Microcks'
    );
    await expect(entries.nth(1)).toHaveText(
      'acme-payments · 2.3.0 · POST /refunds · refus-devise-inconnue · declared errors · provenance: contract · not reviewed · 2026-12-12 · PR 490 · PR open · imported into Microcks, never tested'
    );
    await expect(entries.nth(2)).toHaveText(
      'acme-payments · 2.3.0 · POST /refunds · remboursement-total-devise-jpy · boundary values · provenance: test traffic · reviewed by Inès · 2026-12-11 · PR 488 · closed without merge · delivered for v2.3.0, not yet imported in v2.4.0'
    );
    await expect(entries.nth(3)).toHaveText(
      'acme-payments · 2.3.0 · POST /refunds · remboursement-partiel-25-eur · boundary values · provenance: test traffic · reviewed by Claire · 2026-12-10 · PR 482 · merged · imported into Microcks · last test passed on 2026-12-12 at 09:12 delivered'
    );
    // AC-04: a new pull request of an example adds an entry; the former keeps its own.
    await expect(entries.filter({ hasText: 'remboursement-partiel-25-eur' })).toHaveCount(2);
    await expect(journal.locator('.delivered')).toHaveCount(1);
    await expect(entries.nth(3).getByRole('link', { name: 'PR 482' })).toHaveAttribute('href', 'https://github.com/paiements/acme-payments/pull/482');
  });

  // EP-001-S12 (FR-104, NFR-03): what the last reading of Microcks held of each delivered example, dated, and « stale »
  // beyond the threshold; the server's scenarios prove the reading itself.
  test('shows what Microcks holds of each delivered example and the day it was read, stale beyond the threshold', async ({ page }) => {
    await page.goto('/#overview');
    const journal = page.getByRole('region', { name: 'Delivered examples', exact: true });
    await expect(journal.locator('.microcks')).toHaveText([
      'not yet imported into Microcks',
      'imported into Microcks, never tested',
      'delivered for v2.3.0, not yet imported in v2.4.0',
      'imported into Microcks · last test passed on 2026-12-12 at 09:12'
    ]);
    await expect(journal.locator('.reading')).toHaveText('read in Microcks on 2026-12-13 stale');
    await expect(journal.locator('.stale')).toHaveText('stale');
  });

  test('shows no coverage while no proposal is open in the page', async ({ page }) => {
    await page.goto('/#overview');
    await expect(page.getByRole('region', { name: 'Decision log' })).toBeVisible();
    await expect(page.getByRole('region', { name: /^Coverage by/ })).toHaveCount(0);
  });

  test('shows the coverage of the proposal open in the page', async ({ page }) => {
    // A review link opens the Review; the coverage of that proposal is on the Overview.
    await page.goto('/?proposal=prop-0042');
    await openScreen(page, 'Overview');
    await expect(page.locator('#coverage-summary')).toHaveText('22/24 operations with a nominal, 17/24 with an error');
    const operations = page.locator('.operations tbody tr');
    await expect(operations).toHaveCount(4);
    await expect(operations.first()).toContainText('GET /payments');
    await expect(operations.first()).toContainText('Equivalence partitions');
    await expect(operations.nth(2).locator('.flag')).toBeVisible();
    await expect(operations.nth(3).locator('.none')).toHaveText('no example');
    const coverage = page.locator('.coverage');
    await expect(coverage.getByText('18 / 24 ops')).toBeVisible();
    await expect(coverage.getByText('Boundary values')).toBeVisible();
    await expect(coverage.locator('#state-transitions')).toContainText('2 / 3 transitions');
    await expect(coverage.locator('#state-transitions .missing')).toHaveText('Not covered: status PENDING → CANCELLED');
    await expect(coverage.getByText('11 / 14')).toBeVisible();
  });

  // EP-003-S06 (FR-303): the notice the team space of checkout-team keeps before the merge of the version that breaks what
  // its service calls, and the way to the « Changements » page of the API, where each changed operation names the services
  // seen calling it. The French wording is the Gherkin scenarios' and the view model tests'.
  test('shows the notices to the consumers and opens the « Changements » page of the API, naming the services seen calling each operation', async ({ page }) => {
    await page.goto('/#overview');
    const notices = page.getByRole('region', { name: 'Notices to consumers', exact: true });
    await expect(notices.locator('#consumer-notices li .notice')).toHaveText([
      'acme-payments v2.4.1 → v3.0.0 proposed: refunds.create, called by checkout-service, is affected · 2026-12-09 11:05'
    ]);
    await notices.getByRole('button', { name: 'See the changes' }).click();
    const changes = page.locator('section#changes');
    await expect(changes.locator('h2')).toHaveText('acme-payments');
    await expect(changes.getByRole('columnheader', { name: 'Consumers', exact: true })).toBeVisible();
    await expect(changes.getByRole('cell', { name: 'billing-service · seen in the traffic, checkout-service · seen in the traffic · subscribed, facturation · declared on 2026-12-11' })).toBeVisible();
    await expect(changes.getByRole('cell', { name: 'no consumer seen in the traffic' })).toHaveCount(2);
  });

  // EP-003-S07 (FR-303, NFR-03): a team the traffic does not show declares its subscription from the « Changements » page,
  // is named « déclarée le … » beside the operation, then withdraws it. The French wording is the Gherkin scenarios'.
  test('declares the subscription of the team to an operation from the « Changements » page, then withdraws it', async ({ page }) => {
    await page.goto('/#overview');
    await page.getByRole('region', { name: 'Notices to consumers', exact: true }).getByRole('button', { name: 'See the changes' }).click();
    const subscription = page.getByRole('region', { name: 'Your team\'s subscription' });
    await subscription.getByLabel('Subscription to').selectOption({ label: 'refunds.cancel' });
    await subscription.getByRole('button', { name: 'Declare a subscription' }).click();
    await expect(subscription.getByText('refunds.cancel · declared on 2026-12-12')).toBeVisible();
    await expect(page.getByRole('cell', { name: 'checkout-team · declared on 2026-12-12' })).toBeVisible();
    await subscription.getByRole('button', { name: 'Withdraw the subscription — refunds.cancel · declared on 2026-12-12' }).click();
    await expect(subscription.getByText('refunds.cancel · declared on 2026-12-12')).toHaveCount(0);
    await expect(page.getByRole('cell', { name: 'checkout-team · declared on 2026-12-12' })).toHaveCount(0);
  });

  test('captures the notices to the consumers and the « Changements » page in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 },
        deviceScaleFactor: 2,
        timezoneId: 'UTC',
        locale: 'en-US',
        colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/#overview');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      const notices = page.getByRole('region', { name: 'Notices to consumers', exact: true });
      await expect(notices.locator('#consumer-notices li')).toHaveCount(1);
      await notices.screenshot({ path: `e2e-captures/consumer-notices-${theme}.png` });
      await notices.getByRole('button', { name: 'See the changes' }).click();
      await expect(page.getByRole('region', { name: 'Your team\'s subscription' })).toBeVisible();
      await expect(page.locator('section#changes td.consumers')).toHaveCount(3);
      await page.screenshot({ path: `e2e-captures/changes-consumers-${theme}.png`, fullPage: true });
      await context.close();
    }
  });

  // The mock serves English labels only (it does not choose a language from Accept-Language): the switch is
  // checked on the lang attribute reaching the element and the page.
  test('switches the language to French', async ({ page }) => {
    await page.goto('/#overview');
    await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
    await inLanguage(page, 'Français');
    await expect(page.locator('html')).toHaveAttribute('lang', 'fr');
    await expect(page.locator('microcks-foundry')).toHaveAttribute('lang', 'fr');
  });

  test('switches the theme to dark', async ({ page }) => {
    await page.goto('/#overview');
    await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
    await inDarkColours(page);
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await expect(page.locator('microcks-foundry')).toHaveAttribute('theme', 'deep-ink');
    await expect((await openAccount(page)).getByRole('button', { name: 'Dark', exact: true })).toHaveAttribute('aria-pressed', 'true');
  });

  test('captures the page in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 },
        deviceScaleFactor: 2,
        timezoneId: 'UTC',
        locale: 'en-US',
        colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/?proposal=prop-0042');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await openScreen(page, 'Overview');
      await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
      await expect(page.locator('#decision-log ul.log li')).toHaveCount(4);
      await expect(page.locator('#coverage-summary')).toBeVisible();
      await expect(page.locator('#delivered-examples li')).toHaveCount(4);
      await page.screenshot({ path: `e2e-captures/standalone-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
