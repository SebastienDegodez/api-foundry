import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The channel of an Events API (FR-101, FR-103) in a real browser, against the Microcks mock of e2e/foundry-api.yaml. The scenarios
// are tests/Foundry.UnitTest/EventChannels/event-channel.feature; this journey checks that the answer of the mock reaches the page,
// in both themes. The mock serves English labels only.
//
//   @AC-01 @walking-skeleton
//   Scenario: S1_Karim lit ce que le canal annonce, puis les champs du message, et ses en-têtes à part
//   @AC-02
//   Scenario: S5_Karim choisit le message à lire
//   @AC-05
//   Scenario: S9_Un contenu que Foundry ne détaille pas est dit, sans champ
//   @AC-03 @AC-05
//   Scenario: S24_Un serveur écrit dans un autre fichier est dit tel, sans passer pour un serveur sans adresse

const open = async (page: Page, operation: string) => {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: 'orders-events', exact: true }).click();
  await page.getByRole('navigation', { name: /orders-events/ }).getByRole('button', { name: operation }).click();
};

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await page.getByRole('button', { name: 'Dark colours' }).click();
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the channel of an Events API', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim lit ce que le canal annonce, les champs du message, ses en-têtes à part, puis où se connecter (AC-01, AC-03, AC-04)', async ({ page }) => {
    await open(page, 'SUB orders/created');

    await expect(page.getByRole('heading', { name: 'SUB orders/created' })).toBeVisible();
    await expect(page.getByText('Une commande vient d\'être créée.')).toBeVisible();
    await expect(page.getByText('The API sends the messages.')).toBeVisible();
    const message = page.getByRole('region', { name: 'Message' });
    await expect(message.getByRole('table', { name: 'Content' }).getByRole('rowheader')).toHaveText(['orderId', 'amount', 'currency', 'lines', 'lines[].sku', 'lines[].quantity']);
    await expect(message.getByRole('table', { name: 'Content' }).getByRole('row', { name: /^amount/ })).toHaveText(/integer\s*required · from 1 to 99,999,999/);
    await expect(message.getByRole('table', { name: 'Headers' }).getByRole('rowheader')).toHaveText(['correlationId']);
    await expect(page.getByRole('list', { name: 'Connect' }).getByRole('listitem')).toHaveText([
      /production.*broker\.acme\.example:9093.*kafka-secure.*SCRAM-SHA-512/s, /recette.*recette\.acme\.example:9092.*kafka.*No authentication/s
    ]);
    await expect(page.getByRole('link', { name: 'Download the contract' })).toHaveAttribute('href', /\/api\/portal\/apis\/orders-events\/contract$/);
    await capture(page, 'event-channel');
  });

  test('S5_Karim choisit le message à lire (AC-02)', async ({ page }) => {
    await open(page, 'SUB orders/payments');

    const choice = page.getByRole('group', { name: 'Choose the message to read' });
    await expect(choice.getByRole('radio', { name: 'OrderPaid' })).toBeChecked();
    await expect(page.getByRole('table', { name: 'Content' }).getByRole('rowheader')).toHaveText(['orderId', 'paidAt']);
    await choice.getByRole('radio', { name: 'OrderPaid' }).press('ArrowRight');
    await expect(choice.getByRole('radio', { name: 'OrderRefunded' })).toBeChecked();
    await expect(page.getByRole('table', { name: 'Content' }).getByRole('rowheader')).toHaveText(['orderId', 'reason']);
    await capture(page, 'event-channel-messages');
  });

  test('S9_Un contenu en Avro est dit, sans champ (AC-05)', async ({ page }) => {
    await open(page, 'SUB orders/stock');

    await expect(page.getByText('Described in Avro: Foundry does not show these fields.')).toBeVisible();
    await expect(page.getByRole('region', { name: 'Message' }).getByRole('table')).toHaveCount(0);
    await capture(page, 'event-channel-avro');
  });

  test('S24_Un serveur écrit dans un autre fichier est dit tel, et ceux que le contrat ne déclare pas sont nommés (AC-03, AC-05)', async ({ page }) => {
    await open(page, 'SUB orders/stock');

    const servers = page.getByRole('region', { name: 'Connect' });
    await expect(servers.getByRole('listitem')).toHaveText([/recette.*recette\.acme\.example:9092.*kafka/s, /^relais\s*Foundry could not read this server: the contract places it in another file/]);
    await expect(servers.getByText('The channel names servers the contract does not declare: ancien.')).toBeVisible();
  });
});
