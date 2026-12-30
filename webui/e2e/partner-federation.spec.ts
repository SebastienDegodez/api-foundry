import type { Locator, Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { accountButton } from './topBar';

// A partner company welcomed by its federated identity (FR-603, #604), against the mock of e2e/foundry-api.yaml: Nadia declares
// Lumen Bank in the Administration, Marc chooses « Sign in with Lumen Bank » at the address of its portal and arrives there as its
// administrator, Ana of Norda Bank sees at that address the page of a company that does not exist. The scenarios are
// tests/Foundry.UnitTest/DeclaredPartners/partner-companies.feature, the sign-in at two real providers
// tests/Foundry.IntegrationTest/Api/PartnerFederationTest.cs; Foundry decides who enters, so this journey checks that the pages show
// what it answers. The mock is stateless and knows no session: what Foundry answers a signed-out person, Marc and Ana is
// rewritten in the browser. The mock serves English labels only.
//
//   @AC-01 Scenario: S1_Nadia déclare Lumen Bank avec son émetteur et son administrateur, la décision est tracée
//   @AC-02 Scenario: S2_Marc, authentifié chez l'émetteur de Lumen Bank, arrive sur son portail avec le rôle administrateur
//   @AC-03 Scenario: S3_Ana de Norda Bank voit au portail de Lumen Bank la page d'un portail inexistant
//   @AC-04 Scenario: S4_L'émetteur interne est refusé pour une entreprise partenaire

const companies = (page: Page) => page.getByRole('region', { name: 'Partner companies' });

const NOT_FOUND = {
  status: 404, contentType: 'application/problem+json',
  json: { title: 'Not Found', status: 404, detail: 'Page not found', reason: 'PageNotFound', parameters: [] }
};

async function fillTheDeclaration(page: Page, issuer: string) {
  await companies(page).getByRole('textbox', { name: 'Name of the company' }).fill('Lumen Bank');
  await companies(page).getByRole('textbox', { name: 'Address of the issuer' }).fill(issuer);
  await companies(page).getByRole('textbox', { name: 'E-mail of the administrator' }).fill('marc.roy@lumenbank.example');
}

type Person = { name: string; company: string; portal: string; administrator: boolean };

const MARC: Person = { name: 'Marc Roy', company: 'lumen-bank', portal: 'Lumen Bank', administrator: true };

// Foundry for the person signed in now, none before their sign-in: their portal alone is found.
async function answeringFor(page: Page, signedIn: () => Person | null) {
  await page.route('**/bff/user', route => {
    const person = signedIn();
    return person
      ? route.fulfill({ json: { id: 'm1', name: person.name, provider: 'oidc', groups: [], logoutUrl: '/bff/logout?sid=42' } })
      : route.fulfill({ status: 401, body: '' });
  });
  await page.route('**/api/partner/portals/**', route => {
    const company = new URL(route.request().url()).pathname.split('/').pop();
    const person = signedIn();
    if (person) {
      return company === person.company ? route.fulfill({ json: { company, name: person.portal, signIn: null } }) : route.fulfill(NOT_FOUND);
    }
    return company === 'lumen-bank'
      ? route.fulfill({ json: { company, name: 'Lumen Bank', signIn: '/bff/partners/lumen-bank/login' } })
      : route.fulfill(NOT_FOUND);
  });
  await page.route('**/api/partner/catalogue', route => {
    const person = signedIn();
    return person
      ? route.fulfill({ json: { company: person.company, name: person.portal, apis: [], administrator: person.administrator } })
      : route.fulfill({ status: 401, body: '' });
  });
}

// The contrast of the example a field shows while it is empty (WCAG AA), which the RGAA check of the page does not read.
const contrastOfExample = (field: Locator) => field.evaluate(input => {
  const canvas = document.createElement('canvas').getContext('2d', { willReadFrequently: true })!;
  const luminance = (color: string) => {
    canvas.fillStyle = color;
    canvas.fillRect(0, 0, 1, 1);
    const [red, green, blue] = [...canvas.getImageData(0, 0, 1, 1).data].map(channel => {
      const part = channel / 255;
      return part <= 0.04045 ? part / 12.92 : ((part + 0.055) / 1.055) ** 2.4;
    }) as [number, number, number];
    return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
  };
  const [dark, light] = [luminance(getComputedStyle(input, '::placeholder').color), luminance(getComputedStyle(input).backgroundColor)].sort((a, b) => a - b) as [number, number];
  return (light + 0.05) / (dark + 0.05);
});

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('a partner company welcomed by its federated identity', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_Nadia déclare Lumen Bank, listée avec son émetteur, son administrateur et la décision tracée (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.goto('/#admin');
      const table = companies(page).getByRole('table', { name: 'Partner companies' });
      await expect(table.getByRole('row', { name: /Norda Bank/ })).toContainText('seeded by the settings of the platform');
      await expect(companies(page).getByRole('button', { name: 'Declare the company' })).toBeDisabled();
      for (const field of await companies(page).getByRole('textbox').all()) {
        expect(await contrastOfExample(field)).toBeGreaterThanOrEqual(4.5);
      }
      await fillTheDeclaration(page, 'https://login.lumenbank.example');
      await companies(page).screenshot({ path: `e2e-captures/partner-federation-declare-${name}.png` });

      const declared = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/api/admin/partner-companies'));
      await companies(page).getByRole('button', { name: 'Declare the company' }).click();
      expect((await declared).postDataJSON()).toEqual({ name: 'Lumen Bank', issuer: 'https://login.lumenbank.example', administrator: 'marc.roy@lumenbank.example' });
      await expect(table.getByRole('row', { name: /Lumen Bank/ }).getByRole('cell'))
        .toHaveText(['https://login.lumenbank.example', 'marc.roy@lumenbank.example', '/#portal/lumen-bank', 'declared by Nadia on 2027-01-06', 'ChangeExportWithdraw']);
      await expect(companies(page).getByRole('textbox', { name: 'Name of the company' })).toHaveValue('');
      await companies(page).screenshot({ path: `e2e-captures/partner-federation-declared-${name}.png` });
    });

    test(`S4_L'émetteur interne est refusé sous le formulaire, Lumen Bank absente de la liste (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.route('**/api/admin/partner-companies', route => route.request().method() === 'POST'
        ? route.fulfill({
            status: 422, contentType: 'application/problem+json',
            json: { title: 'Unprocessable Entity', status: 422, detail: 'this issuer is reserved for internal use', reason: 'PartnerIssuerReserved', parameters: [] }
          })
        : route.fallback());
      await page.goto('/#admin');
      await fillTheDeclaration(page, 'https://login.acme.example');
      await companies(page).getByRole('button', { name: 'Declare the company' }).click();
      await expect(companies(page).getByRole('alert')).toHaveText('This issuer is reserved for internal use');
      await expect(companies(page).getByRole('row', { name: /Lumen Bank/ })).toHaveCount(0);
      await expect(companies(page).getByRole('textbox', { name: 'Address of the issuer' })).toHaveValue('https://login.acme.example');
      await companies(page).screenshot({ path: `e2e-captures/partner-federation-refused-${name}.png` });
    });

    test(`S2_Marc choisit « Se connecter avec Lumen Bank » et arrive sur son portail, administrateur (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      let signedIn: Person | null = null;
      await answeringFor(page, () => signedIn);
      // The provider of Lumen Bank signs Marc in and sends him back to the address of the portal.
      await page.route('**/bff/partners/lumen-bank/login', async route => {
        signedIn = MARC;
        await route.fulfill({ status: 200, contentType: 'text/html', body: '<!doctype html><html lang="en"><title>Lumen Bank</title><main><a href="/#portal/lumen-bank">Continue</a></main></html>' });
      });
      await page.goto('/#portal/lumen-bank');
      const signIn = page.getByRole('link', { name: 'Sign in with Lumen Bank' });
      await expect(signIn).toBeVisible();
      await expect(page.getByRole('textbox')).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/partner-federation-sign-in-${name}.png`, fullPage: true });

      await signIn.click();
      await page.getByRole('link', { name: 'Continue' }).click();
      const bar = page.getByRole('banner');
      await expect(bar.getByText('Partner · Lumen Bank')).toBeVisible();
      await expect(bar.getByText('role: administrator')).toBeVisible();
      await expect(page.getByText('No API is open to Lumen Bank yet.')).toBeVisible();
      await expect(accountButton(page)).toBeVisible();
      await page.screenshot({ path: `e2e-captures/partner-federation-portal-${name}.png`, fullPage: true });
    });

    test(`S3_Ana de Norda Bank voit au portail de Lumen Bank la page d'une entreprise inexistante (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await answeringFor(page, () => ({ name: 'Ana Silva', company: 'norda-bank', portal: 'Norda Bank', administrator: true }));
      await page.goto('/#portal/entreprise-inexistante');
      await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible();
      const nowhere = await page.getByRole('main').innerText();
      await page.goto('/#portal/lumen-bank');
      await page.reload();
      await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible();
      expect(await page.getByRole('main').innerText()).toBe(nowhere);
      await expect(page.getByRole('region', { name: 'Page not found' }).getByRole('link', { name: 'Back to the partner portal' })).toBeVisible();
      await expect(page.getByText(/Lumen|Norda/)).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/partner-federation-not-found-${name}.png`, fullPage: true });
      await page.getByRole('link', { name: 'Back to the partner portal' }).click();
      await expect(page.getByRole('banner').getByText('Partner · Norda Bank')).toBeVisible();
    });
  }

  test('S2_une connexion qui n\'aboutit pas ramène Marc à l\'adresse du portail, qui le dit', async ({ page }) => {
    await answeringFor(page, () => null);
    await page.goto('/?login_error=access_denied#portal/lumen-bank');
    await expect(page.getByRole('alert')).toHaveText('The sign-in with Lumen Bank did not complete. Try again.');
    await expect(page.getByRole('link', { name: 'Sign in with Lumen Bank' })).toBeVisible();
    await page.screenshot({ path: 'e2e-captures/partner-federation-sign-in-refused.png', fullPage: true });
  });
});
