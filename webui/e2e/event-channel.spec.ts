import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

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
//
// tests/Foundry.UnitTest/ChannelMocks/event-mock.feature:
//   @AC-01 @walking-skeleton
//   Scenario: S1_Karim lit chaque exemple, et sait lequel est relu
//   @AC-02 @AC-04
//   Scenario: S4_Karim lit où Microcks envoie les messages, et tous les combien
//   @AC-03
//   Scenario: S19_À côté de Kafka, un protocole que Microcks ne dit pas servir garde son doute
//   @AC-03
//   Scenario: S7_Quand Microcks n'envoie pas ces messages, la page dit pourquoi et ne donne aucune adresse

const open = async (page: Page, operation: string) => {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: 'orders-events', exact: true }).click();
  await page.getByRole('navigation', { name: /orders-events/ }).getByRole('button', { name: operation }).click();
};

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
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

  test('S1_Karim lit chaque exemple d\'un message, contenu et en-têtes, et l\'ouvre dans Microcks (AC-01, AC-04)', async ({ page }) => {
    await open(page, 'SUB orders/created');

    const examples = page.getByRole('region', { name: 'Examples of the message' });
    await expect(examples.getByText('from the contract')).toBeVisible();
    await expect(examples.getByText('not reviewed in Foundry')).toBeVisible();
    await expect(examples.getByRole('term')).toHaveText('correlationId');
    await expect(examples.getByRole('figure', { name: 'Content of the example' })).toContainText('"orderId": "ord_48Kp2"');
    const link = page.getByRole('region', { name: 'Listen to the mock' }).getByRole('link', { name: 'Open in Microcks' });
    await expect(link).toHaveAttribute('href', /#\/services\/orders-events:1\.2\.0\?operation=SUBSCRIBE%20orders%2Fcreated&exchange=commande-deux-articles$/);

    await examples.getByRole('radio', { name: 'commande-en-dollars' }).check();
    await expect(examples.getByText('from another file imported in Microcks')).toBeVisible();
    await expect(examples.getByRole('figure', { name: 'Content of the example' })).toContainText('"currency": "USD"');
    await expect(link).toHaveAttribute('href', /&exchange=commande-en-dollars$/);
  });

  test('S4_Karim copie où écouter le mock, le protocole et l\'intervalle (AC-02)', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    await open(page, 'SUB orders/created');

    const mock = page.getByRole('region', { name: 'Listen to the mock' });
    await expect(mock.getByText('Microcks sends the examples every 3 seconds.')).toBeVisible();
    const kafka = mock.getByRole('region', { name: 'Kafka' });
    await kafka.getByRole('group', { name: 'Topic' }).getByRole('button', { name: 'Copy' }).click();
    await expect(mock.getByRole('status')).toHaveText('Copied');
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe('ordersevents-1.2.0-orders-created');
    await kafka.getByRole('button', { name: 'Copy everything' }).click();
    await expect.poll(() => page.evaluate(() => navigator.clipboard.readText()))
      .toBe('Protocol: Kafka\nBroker: kafka.recette.acme.example:9092\nTopic: ordersevents-1.2.0-orders-created\nInterval: 3 seconds');
    await expect(mock.getByRole('region', { name: 'WebSocket' }).getByRole('group', { name: 'Address' })).toContainText('microcks.acme.example:8081/api/ws/orders-events/1.2.0/orders/created');
  });

  test('S3_S19_Chaque exemple est rangé sous son message, un broker inconnu est dit, et un protocole dont Microcks ne dit rien (AC-01, AC-02, AC-03)', async ({ page }) => {
    await open(page, 'SUB orders/payments');

    const examples = page.getByRole('region', { name: 'Examples of the message' });
    await expect(examples).toContainText('payée-par-carte');
    await page.getByRole('radio', { name: 'OrderRefunded' }).check();
    await expect(examples).toContainText('article-rendu');
    await expect(examples).not.toContainText('payée-par-carte');
    const mock = page.getByRole('region', { name: 'Listen to the mock' });
    await expect(mock.getByRole('region', { name: 'Kafka' })).toContainText('Microcks does not give the address to connect to. Ask the team that runs it.');
    await expect(mock.getByRole('region', { name: 'Kafka' })).not.toContainText('does not tell');
    await expect(mock.getByRole('region', { name: 'MQTT' })).toContainText('Microcks does not tell whether it sends over MQTT. Ask the team that runs it.');
    await capture(page, 'event-channel-not-told');
  });

  test('S7_Quand Microcks n\'envoie pas ces messages, la page le dit et ne donne aucune adresse (AC-03)', async ({ page }) => {
    await open(page, 'PUB orders/cancel');

    const mock = page.getByRole('region', { name: 'Listen to the mock' });
    await expect(mock.getByText('Microcks does not send these messages: no sending interval is set for this channel.')).toBeVisible();
    await expect(mock.getByRole('button')).toHaveCount(0);
    await expect(mock.getByRole('group')).toHaveCount(0);
    await expect(page.getByRole('region', { name: 'Examples of the message' })).toContainText('annulation-client');
    await capture(page, 'event-channel-not-sent');
  });

  test('S24_Un serveur écrit dans un autre fichier est dit tel, et ceux que le contrat ne déclare pas sont nommés (AC-03, AC-05)', async ({ page }) => {
    await open(page, 'SUB orders/stock');

    const servers = page.getByRole('region', { name: 'Connect' });
    await expect(servers.getByRole('listitem')).toHaveText([/recette.*recette\.acme\.example:9092.*kafka/s, /^relais\s*Foundry could not read this server: the contract places it in another file/]);
    await expect(servers.getByText('The channel names servers the contract does not declare: ancien.')).toBeVisible();
  });
});
