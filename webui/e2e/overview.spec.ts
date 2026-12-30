import { expect, test } from './a11ylint';

test.describe('standalone Overview', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('shows the counts and the decision log served by the contract', async ({ page }) => {
    await page.goto('/');
    const overview = page.getByRole('region', { name: 'Overview', exact: true });
    await expect(overview).toBeVisible();
    await expect(page.getByText('Waiting for your decision')).toBeVisible();
    await expect(page.getByText('examples to review')).toBeVisible();
    await expect(page.locator('#built-by-figure')).toHaveText('85%');
    await expect(page.getByText('4 from Microcks')).toBeVisible();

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
    await page.goto('/');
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
    await page.goto('/');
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

  test('shows the contract against its traffic (zone 6)', async ({ page }) => {
    await page.goto('/');
    const traffic = page.locator('.contract-traffic');
    await expect(traffic.locator('tbody tr')).toHaveCount(3);
    await expect(traffic.getByText('Acme Payments API 1.0.0').first()).toBeVisible();
    await expect(traffic.getByText('Called 38 times, not in the contract')).toBeVisible();
    await expect(traffic.getByText('Undocumented query parameter currency, in 120 of 214 calls')).toBeVisible();
    await expect(traffic.getByText('Not observed for 7 days')).toBeVisible();
    await expect(traffic.locator('.impact.non-breaking')).toHaveCount(2);
    await expect(traffic.getByText('Acme Payments API 1.0.0: 2 parameter names that read as values or carry credentials, never shown')).toBeVisible();
    // The contract no call counted for stays out of the compact view.
    await expect(traffic.getByText('Acme Refunds API 1.2.0')).toHaveCount(0);
  });

  test('counts the divergences to judge, names the mode and leads to « Quality »', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('#to-judge-count')).toHaveText('0');
    await expect(page.getByText('divergences to judge')).toBeVisible();
    await expect(page.locator('#divergence-mode')).toHaveText('Mode: Alert and PR');
    const traffic = page.locator('.contract-traffic');
    await expect(traffic.getByRole('button', { name: /^Review / })).toHaveCount(2);
    await traffic.getByRole('button', { name: /^Review / }).first().click();
    await expect(page.getByRole('heading', { level: 2, name: 'Quality' })).toBeVisible();
  });

  test('says in zone 7 that the open proposals are elsewhere when none is open in the page', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('.coverage .hint')).toHaveText(
      'Coverage shows for the proposal open on this page; 2 proposals of the team space are waiting for a decision.'
    );
    await expect(page.locator('#coverage-summary')).toHaveCount(0);
  });

  test('shows the coverage of the proposal open in the page (zone 7)', async ({ page }) => {
    // A review link opens the Review; the coverage of that proposal is on the Overview.
    await page.goto('/?proposal=prop-0042');
    await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Overview' }).click();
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
    await page.goto('/');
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
    await page.goto('/');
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
      await page.goto('/');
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
    await page.goto('/');
    await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
    await page.locator('#language').selectOption('fr');
    await expect(page.locator('html')).toHaveAttribute('lang', 'fr');
    await expect(page.locator('microcks-foundry')).toHaveAttribute('lang', 'fr');
    await expect(page.locator('#language-label')).toHaveText('Langue');
  });

  test('switches the theme to dark', async ({ page }) => {
    await page.goto('/');
    await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
    await page.getByRole('button', { name: 'Dark colours' }).click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await expect(page.locator('microcks-foundry')).toHaveAttribute('theme', 'deep-ink');
    await expect(page.locator('#theme')).toHaveAttribute('aria-pressed', 'true');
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
      await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Overview' }).click();
      await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
      await expect(page.locator('#decision-log ul.log li')).toHaveCount(4);
      await expect(page.locator('#coverage-summary')).toBeVisible();
      await expect(page.locator('.contract-traffic tbody tr')).toHaveCount(3);
      await expect(page.locator('#delivered-examples li')).toHaveCount(4);
      await page.screenshot({ path: `e2e-captures/standalone-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
