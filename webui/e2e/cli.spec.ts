import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The page « La CLI de vos API » of the portal (FR-501, FR-502), against the Microcks mock of e2e/foundry-api.yaml. The web UI
// has no Gherkin runner: this journey is the acceptance test of the scenario below.
//
//   @AC-04 @AC-maquette-1 @visual @happy-path
//   Scenario: S4_Karim copie la commande de refunds.create depuis la page « La CLI de vos API »
//     Given Karim, sur la page « Connecter un agent » du portail
//     When il ouvre la page de la CLI et copie la commande
//     Then le presse-papiers contient la commande complète, prête à coller
//     And la page montre la réponse du mock et annonce deux cibles, le mock par défaut et la recette, et aucune autre
//     And elle décrit la ligne par défaut, --json et la valeur de chaque code de sortie
//
//   @AC-04 @happy-path (api-discovery)
//   Scenario: S5_Karim lit combien d'API de ses espaces la CLI appelle
//     Given Karim est membre de checkout-team et de loyalty-team, qui possèdent 9 API, et 3 API n'ont pas de propriétaire
//     When il ouvre la page « La CLI de vos API »
//     Then « D'où vient cette CLI » montre « 9 API de checkout-team et loyalty-team »
//
//   @AC-05 @happy-path (operation-call)
//   Scenario: Karim lit que l'écriture est désactivée par défaut hors du mock
//     When il ouvre la page « La CLI de vos API »
//     Then « D'où vient cette CLI » porte la ligne « écriture désactivée par défaut hors mock »
//
//   @AC-05 @happy-path (operation-call)
//   Scenario: Karim copie la commande qui décrit l'opération en JSON
//     When il ouvre la page « La CLI de vos API » et choisit refunds.create
//     Then la commande avec --schema se copie, à côté de l'appel
//
//   @AC-06 @happy-path (agent-sheets)
//   Scenario: Karim copie la commande qui écrit les fiches d'une API pour son agent
//     When il ouvre la page « La CLI de vos API » et choisit acme-payments
//     Then « foundry agent-doc acme-payments » se copie
//
// The page of refunds.create other journeys read has no parameter in its path: this one gives it the contract of
// acme-payments the command line is tested with (tests/Resources/reference/foundry-call), its reviewed example included.
// English labels only. The captures go to e2e-captures/, in Paper and Deep Ink.

const COMMAND = 'foundry call acme-payments refunds.create pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST';
const SCHEMA = 'foundry call acme-payments refunds.create --schema';
const ANSWER = '201 · refundId rf_7Hk2Qa · status ACCEPTED (mock)';
const KEY = 'POST /payments/{paymentId}/refunds';

const field = (name: string, place: string, kind = 'string') => ({
  name, place, required: true, type: { kind, items: null, format: null, unit: null },
  rules: { values: [], minimum: null, maximum: null, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null }
});

const givePayments = (page: Page) => page.route('**/api/portal/apis/acme-payments/operations/refunds.create', async route => {
  const response = await route.fetch();
  const read = await response.json();
  const body = '{"amount":2500,"currency":"EUR","reason":"CUSTOMER_REQUEST"}';
  read.operation = {
    ...read.operation, key: KEY, fields: [field('paymentId', 'path'), field('amount', 'body', 'integer'), field('currency', 'body'), field('reason', 'body')],
    examples: { ...read.operation.examples, reviewed: [{ ...read.operation.examples.reviewed[0], example: 'remboursement-partiel',
      exchange: { request: body, status: '201', response: '{"refundId":"rf_7Hk2Qa","status":"ACCEPTED"}' } }] },
    trial: { ...read.operation.trial, examples: [{ example: 'remboursement-partiel', kind: 'nominal', status: '201',
      request: { method: 'POST', path: '/payments/pay_31Fz9c/refunds', query: '', headers: { 'Content-Type': 'application/json' }, body } }] }
  };
  await route.fulfill({ response, json: read });
});

// The catalogue as Karim is served it: 9 APIs of his two team spaces, 3 no team owns, and acme-payments of another team.
const giveCatalogueOfKarim = (page: Page) => page.route('**/api/portal/catalogue?*', async route => {
  const response = await route.fetch();
  const read = await response.json();
  const payments = read.apis.find((api: { name: string }) => api.name === 'acme-payments');
  const owned = (count: number, team: string | null) => Array.from({ length: count }, (_, index) =>
    ({ ...payments, name: `${team ?? 'unowned'}-api-${index + 1}`, owner: team ? { kind: 'team', teams: [team] } : { kind: 'common', teams: [] } }));
  await route.fulfill({ response, json: { ...read, myTeams: ['checkout-team', 'loyalty-team'], apis: [payments, ...owned(6, 'checkout-team'), ...owned(3, 'loyalty-team'), ...owned(3, null)] } });
});

test.describe('the page of the command line', () => {
  test.use({ permissions: ['clipboard-read', 'clipboard-write'], deviceScaleFactor: 2 });

  // The page may ask for the catalogue again as a test ends: its answer is then gone, which is no failure of the page.
  test.afterEach(({ page }) => page.unrouteAll({ behavior: 'ignoreErrors' }));

  for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
    test(`S4_Karim copie la commande de refunds.create depuis la page « La CLI de vos API » (${name})`, async ({ page }) => {
      await page.setViewportSize({ width: 1440, height: 900 });
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await givePayments(page);
      await giveCatalogueOfKarim(page);
      await page.goto('/#agents');
      await page.getByRole('button', { name: 'Open the page of the CLI' }).click();

      const cli = page.getByRole('region', { name: 'The CLI of your APIs' });
      await expect(cli.getByRole('heading', { level: 2 })).toHaveText('The CLI of your APIs');
      await expect(page.getByRole('navigation', { name: 'Company' }).getByRole('button', { name: 'Connect an agent' })).toHaveAttribute('aria-current', 'page');
      await cli.getByRole('combobox', { name: 'API' }).selectOption('acme-payments');
      await expect(cli.getByRole('combobox', { name: 'Operation' })).toHaveValue('refunds.create');
      const terminal = cli.getByRole('region', { name: 'refunds.create' });
      await expect(terminal.getByText(COMMAND, { exact: true })).toBeVisible();
      await expect(terminal.getByText(ANSWER, { exact: true })).toBeVisible();

      await terminal.getByRole('button', { name: 'Copy the command' }).click();
      await expect(cli.getByRole('status').first()).toHaveText('Command copied');
      expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(COMMAND);
      const schema = cli.getByRole('region', { name: 'Describe the operation' });
      await expect(schema.getByText(SCHEMA, { exact: true })).toBeVisible();
      await schema.getByRole('button', { name: 'Copy the --schema command' }).click();
      await expect(schema.getByRole('status')).toHaveText('--schema command copied');
      expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(SCHEMA);
      const sheets = cli.getByRole('region', { name: 'Give your agent the operations of an API' });
      await sheets.getByRole('button', { name: 'Copy the agent-doc command' }).click();
      await expect(sheets.getByRole('status')).toHaveText('agent-doc command copied');
      expect(await page.evaluate(() => navigator.clipboard.readText())).toBe('foundry agent-doc acme-payments');
      const output = cli.getByRole('region', { name: 'Read the answer' });
      await expect(output.getByRole('term')).toHaveText(['By default', '--json']);
      const exit = cli.getByRole('region', { name: 'Exit codes' });
      await expect(exit.getByRole('term')).toHaveText(['0', '1', '2', '3']);
      await expect(exit.getByRole('definition')).toHaveText([/^Success/, /^Usage error/, /^Declared error/, /^Undeclared response, or service unavailable/]);
      const origin = cli.getByRole('region', { name: 'Where this CLI comes from' });
      await expect(origin.getByRole('definition').first()).toHaveText('9 APIs of checkout-team and loyalty-team');
      await expect(origin.getByRole('term')).toHaveText(['Contracts', 'Command shown', 'Access', '--allow-write']);
      await expect(origin.getByRole('definition').last()).toContainText('writing disabled by default outside the mock');
      const brings = cli.getByRole('region', { name: 'What the CLI brings' });
      await expect(brings.getByRole('term')).toHaveText(['Mock or recette', 'One CLI', 'Discover', 'Same names']);
      await expect(brings.getByRole('definition').first()).toContainText('--target recette');
      await expect(brings.getByRole('definition').first()).toContainText('FOUNDRY_RECETTE_SECRET_');
      expect(await cli.innerText()).not.toMatch(/--format|production/);
      expect(await page.evaluate(() => document.documentElement.dataset.theme)).toBe(theme);
      await page.screenshot({ path: `e2e-captures/cli-${name}.png`, fullPage: true });

      await cli.getByRole('button', { name: 'Back to Connect an agent' }).click();
      await expect(page.getByRole('heading', { level: 2, name: 'Connect an AI agent' })).toBeVisible();
      // This page reads the catalogue again: let that read end before the test does, or its route fails on a disposed answer.
      await page.unrouteAll({ behavior: 'wait' });
    });
  }
});
