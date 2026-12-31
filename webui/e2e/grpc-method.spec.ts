import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The methods of a gRPC service (FR-101, FR-103, FR-105) in a real browser, against the Microcks mock of e2e/foundry-api.yaml. The
// scenarios are tests/Foundry.UnitTest/GrpcMethods/grpc-method.feature; this journey checks that the answer of the mock reaches the page,
// in both themes. The mock serves English labels only.

const SERVICE = 'acme.payments.v1.RefundService';

const openApi = async (page: Page) => {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: /^Filter and sort/ }).click();
  await page.getByRole('group', { name: 'Protocol', exact: true }).getByRole('button', { name: 'gRPC' }).click();
  await page.getByRole('button', { name: SERVICE, exact: true }).click();
};

const open = async (page: Page, method: string) => {
  await openApi(page);
  await page.getByRole('navigation', { name: /RefundService/ }).getByRole('button', { name: method }).click();
  await expect(page.getByRole('heading', { name: method })).toBeVisible();
};

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the methods of a gRPC service', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('Karim trouve un service gRPC par le filtre protocole, et voit ses méthodes et leurs flux', async ({ page }) => {
    await openApi(page);

    await expect(page.locator('#api-header .chip').first()).toHaveText('gRPC');
    const methods = page.getByRole('region', { name: 'Methods' });
    await expect(methods.getByRole('listitem')).toHaveCount(4);
    await expect(methods.getByRole('listitem').nth(1)).toContainText('Stream received: you send one message, the service gives several');
    await expect(page.getByRole('region', { name: 'Files to find elsewhere' }).getByRole('listitem')).toHaveText('acme/common/v1/money.proto');
    await expect(page.getByText('on a port of its own, whose address Foundry does not know')).toBeVisible();
    await expect(page.getByRole('link', { name: 'Download the contract' })).toHaveAttribute('href', new RegExp(`/api/portal/apis/${SERVICE}/contract$`));
    const card = page.getByRole('region', { name: 'API card' });
    await expect(card.getByRole('term')).toHaveText(['Owner', 'Contract', 'Traffic', 'Audit', 'Updated']);
    await expect(card.getByRole('definition').nth(2)).toHaveText('–');
    await expect(card.getByRole('definition').nth(3)).toHaveText('–');
    await capture(page, 'grpc-methods');
    await methods.getByRole('button', { name: 'CreateRefund' }).click();
    await expect(page.getByRole('heading', { name: 'CreateRefund' })).toBeVisible();
  });

  test('L\'onglet Qualité d\'un service gRPC montre un tiret pour l\'audit et les écarts, que Foundry ne lit pas', async ({ page }) => {
    await openApi(page);
    await page.getByRole('tab', { name: 'Quality' }).click();

    await expect(page.getByRole('region', { name: 'Audit' }).getByRole('paragraph')).toHaveText('–');
    await expect(page.getByRole('region', { name: 'Contract / traffic divergences' }).getByRole('paragraph')).toHaveText('–');
    await capture(page, 'grpc-quality');
  });

  test('Karim lit le message envoyé et le message reçu, champ par champ', async ({ page }) => {
    await open(page, 'CreateRefund');

    const sent = page.getByRole('region', { name: 'Message you send' });
    await expect(sent.getByRole('table').getByRole('rowheader')).toHaveText(['payment_id', 'amount', 'reasons', 'labels', 'note', 'card', 'iban']);
    await expect(sent.getByRole('row', { name: /^1 payment_id/ })).toHaveText(/string\s*one value/);
    await expect(sent.getByRole('row', { name: /^3 reasons/ })).toHaveText(/string\s*list/);
    await expect(sent.getByRole('row', { name: /^8 iban/ })).toHaveText(/one at most of the choice destination/);
    await expect(sent).toContainText('Le paiement à rembourser');
    await expect(sent).toContainText('Numbers and names no longer used: 4');
    const choice = sent.getByRole('group', { name: 'Message to read' });
    await choice.getByRole('radio', { name: 'RefundRequest' }).press('ArrowRight');
    await expect(sent.getByRole('table', { name: 'Fields of Money' })).toBeVisible();
    await choice.getByRole('radio', { name: 'RefundRequest' }).check({ force: true });
    await expect(page.getByRole('region', { name: 'Message you receive' }).getByRole('table', { name: 'Fields of RefundReply' })).toBeVisible();
    await expect(page.getByRole('table', { name: 'Values of Status' }).getByRole('row', { name: /^1 STATUS_PENDING/ })).toBeVisible();
    await capture(page, 'grpc-method');
  });

  test('Karim voit le sens d\'un flux, et que le mock ne le sert pas en entier', async ({ page }) => {
    await open(page, 'WatchRefunds');

    await expect(page.getByRole('region', { name: 'Messages you receive, in a stream' })).toBeVisible();
    await expect(page.getByRole('region', { name: 'What the mock of Microcks serves' })).toContainText('it gives a single message, then closes');
    await capture(page, 'grpc-method-stream');
  });

  test('Karim copie la commande grpcurl', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    await open(page, 'SendReceipts');

    await expect(page.getByRole('region', { name: 'The call to copy' })).toContainText('Give MOCK_GRPC the address of the mock');
    await page.getByRole('button', { name: 'Copy the grpcurl command' }).click();
    await expect(page.getByRole('figure', { name: 'grpcurl command' }).getByRole('status')).toHaveText('Copied');
    expect(await page.evaluate(() => navigator.clipboard.readText())).toMatch(/^grpcurl -plaintext \\\n {2}-d '\{.*\}' \\\n {2}"\$MOCK_GRPC" 'acme\.payments\.v1\.RefundService\/SendReceipts'$/);
  });

  test('La page dit ce que le contrat importe et que Microcks ne tient pas', async ({ page }) => {
    await open(page, 'DisputeRefund');

    await expect(page.getByRole('region', { name: 'Files Microcks does not hold' }).getByRole('listitem')).toHaveText('acme/common/v1/money.proto');
    await expect(page.getByRole('region', { name: 'Message you send' })).toContainText('type missing from the contract');
    await expect(page.getByRole('region', { name: 'Message you receive' })).toContainText('google.protobuf.Empty is a type that Google gives');
    await expect(page.getByRole('figure')).toHaveCount(0);
    await capture(page, 'grpc-method-missing');
  });

  test('La page des changements dit que les versions ne sont pas comparées', async ({ page }) => {
    await openApi(page);
    await page.getByRole('tab', { name: 'Changes' }).click();

    await expect(page.getByText('Foundry does not compare the versions of a gRPC service yet')).toBeVisible();
  });
});
