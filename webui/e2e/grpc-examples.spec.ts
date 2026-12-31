import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The examples of a method of a gRPC service, the address of its mock and its call to it (FR-104, FR-105) in a real browser, against the
// Microcks mock of e2e/foundry-api.yaml. The scenarios are tests/Foundry.UnitTest/GrpcMocks/grpc-mock.feature; this journey checks that the
// answer of the mock reaches the page, in both themes. The mock serves English labels only.
//
//   @AC-01 @walking-skeleton
//   Scenario: S1_Karim lit la demande et la réponse de chaque exemple, et sait lequel est relu
//   @AC-02
//   Scenario: S2_Karim copie la commande d'un exemple, que le mock reconnaît
//   @AC-02
//   Scenario Outline: S8_Quand le mock rend un autre exemple à la demande, la page le dit et ne donne pas de commande
//   @AC-03
//   Scenario: S5_Sans adresse, la page le dit et nomme le réglage, sans rien inventer
//   @AC-01
//   Scenario: S14_Une méthode sans exemple dit que le mock n'a rien à répondre

const open = async (page: Page, method: string) => {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: /^Filter and sort/ }).click();
  await page.getByRole('group', { name: 'Protocol', exact: true }).getByRole('button', { name: 'gRPC' }).click();
  await page.getByRole('button', { name: 'acme.payments.v1.RefundService', exact: true }).click();
  await page.getByRole('navigation', { name: /RefundService/ }).getByRole('button', { name: method }).click();
  await expect(page.getByRole('heading', { name: method })).toBeVisible();
  return { served: page.getByRole('region', { name: 'What the mock of Microcks serves' }), examples: page.getByRole('region', { name: 'Examples of the mock' }) };
};

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the examples of a method of a gRPC service', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim lit chaque exemple, sait lequel est relu, et copie sa commande (AC-01, AC-02)', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    const { served, examples } = await open(page, 'CreateRefund');

    await expect(served).toContainText('The mock answers at this address, without TLS: mocks.acme.example:9090');
    await expect(examples).toContainText('it always gives the same example');
    await expect(examples.getByText('reviewed', { exact: true })).toBeVisible();
    await expect(examples.getByRole('figure', { name: 'Request of the example' })).toContainText('"units": "4990"');
    await expect(examples.getByRole('figure', { name: 'Response of the example' })).toContainText('"status": "STATUS_DONE"');
    await expect(examples.getByRole('link', { name: 'Open the example in Microcks' })).toHaveAttribute('href', /operation=CreateRefund&exchange=Remboursement%20total$/);
    await expect(examples).toContainText('The mock answers this request with this example.');
    await examples.getByRole('button', { name: 'Copy the example command' }).click();
    await expect(examples.getByRole('figure', { name: 'grpcurl command of the example' }).getByRole('status')).toHaveText('Copied');
    expect(await page.evaluate(() => navigator.clipboard.readText())).toMatch(/^grpcurl -plaintext \\\n {2}-d '\{"payment_id":"PAY-1".*\}' \\\n {2}'mocks\.acme\.example:9090' 'acme\.payments\.v1\.RefundService\/CreateRefund'$/);
    await capture(page, 'grpc-examples');
  });

  test('S8_Un exemple que le mock ne rend pas est dit tel, sans commande (AC-02)', async ({ page }) => {
    const { examples } = await open(page, 'CreateRefund');

    await examples.getByRole('radio', { name: 'Remboursement total' }).press('ArrowRight');
    await expect(examples.getByRole('radio', { name: 'Paiement inconnu' })).toBeChecked();
    await expect(examples).toContainText('The mock answers this request with another example: “Remboursement total”.');
    await expect(examples.getByRole('figure', { name: 'Error of the example, with the status NOT_FOUND' })).toContainText('Aucun paiement PAY-9');
    await expect(examples.getByText('not reviewed in Foundry')).toBeVisible();
    await expect(examples.getByRole('figure', { name: 'grpcurl command of the example' })).toHaveCount(0);
    await capture(page, 'grpc-examples-another');
  });

  test('S5_Sans adresse, la page le dit et nomme le réglage (AC-03)', async ({ page }) => {
    const { served, examples } = await open(page, 'SendReceipts');

    await expect(served).toContainText('Foundry does not know the address of the mock');
    await expect(served).toContainText('FOUNDRY_MICROCKS_GRPC_URL');
    await expect(served).toContainText('give the variable MOCK_GRPC the address');
    await expect(examples.getByRole('figure', { name: 'grpcurl command of the example' })).toContainText('"$MOCK_GRPC"');
    await capture(page, 'grpc-examples-no-address');
  });

  test('S14_Une méthode sans exemple dit que le mock n\'a rien à répondre', async ({ page }) => {
    const { examples } = await open(page, 'DisputeRefund');

    await expect(examples).toContainText('Microcks holds no example of this method: its mock has nothing to answer.');
    await expect(examples.getByRole('figure')).toHaveCount(0);
    await capture(page, 'grpc-examples-none');
  });
});
