import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The page « La CLI de vos API » of the portal (FR-501, FR-502), against the Microcks mock of e2e/foundry-api.yaml. The web UI
// has no Gherkin runner: this journey is the acceptance test of the scenario below.
//
//   @AC-04 @AC-maquette-1 @visual @happy-path
//   Scenario: S4_Karim copie la commande de refunds.create depuis la page « La CLI de vos API »
//     Given Karim, sur la page « Pour les agents » du portail
//     When il ouvre la page de la CLI et copie la commande
//     Then le presse-papiers contient la commande complète, prête à coller
//     And la page montre la réponse du mock et n'annonce aucune cible autre que le mock
//     And elle décrit la ligne par défaut, --json et la valeur de chaque code de sortie
//
// The page of refunds.create other journeys read has no parameter in its path: this one gives it the contract of
// acme-payments the command line is tested with (tests/Resources/reference/foundry-call), its reviewed example included.
// English labels only. The captures go to e2e-captures/, in Paper and Deep Ink.

const COMMAND = 'foundry call acme-payments refunds.create pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST';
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

test.describe('the page of the command line', () => {
  test.use({ permissions: ['clipboard-read', 'clipboard-write'], deviceScaleFactor: 2 });

  for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
    test(`S4_Karim copie la commande de refunds.create depuis la page « La CLI de vos API » (${name})`, async ({ page }) => {
      await page.setViewportSize({ width: 1440, height: 900 });
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await givePayments(page);
      await page.goto('/#agents');
      await page.getByRole('button', { name: 'Open the page of the CLI' }).click();

      const cli = page.getByRole('region', { name: 'The CLI of your APIs' });
      await expect(cli.getByRole('heading', { level: 2 })).toHaveText('The CLI of your APIs');
      await expect(page.getByRole('navigation', { name: 'Portal' }).getByRole('button', { name: 'For agents' })).toHaveAttribute('aria-current', 'page');
      await cli.getByRole('combobox', { name: 'API' }).selectOption('acme-payments');
      await expect(cli.getByRole('combobox', { name: 'Operation' })).toHaveValue('refunds.create');
      const terminal = cli.getByRole('region', { name: 'refunds.create' });
      await expect(terminal.getByText(COMMAND, { exact: true })).toBeVisible();
      await expect(terminal.getByText(ANSWER, { exact: true })).toBeVisible();

      await terminal.getByRole('button', { name: 'Copy the command' }).click();
      await expect(cli.getByRole('status')).toHaveText('Command copied');
      expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(COMMAND);
      const output = cli.getByRole('region', { name: 'Read the answer' });
      await expect(output.getByRole('term')).toHaveText(['By default', '--json']);
      const exit = cli.getByRole('region', { name: 'Exit codes' });
      await expect(exit.getByRole('term')).toHaveText(['0', '1', '2', '3']);
      await expect(exit.getByRole('definition')).toHaveText([/^Success/, /^Usage error/, /^Declared error/, /^Undeclared response, or service unavailable/]);
      expect(await cli.innerText()).not.toMatch(/--target|--allow-write|--format/);
      expect(await page.evaluate(() => document.documentElement.dataset.theme)).toBe(theme);
      await page.screenshot({ path: `e2e-captures/cli-${name}.png`, fullPage: true });

      await cli.getByRole('button', { name: 'Back to For agents' }).click();
      await expect(page.getByRole('heading', { level: 2, name: 'Connect an AI agent' })).toBeVisible();
    });
  }
});
