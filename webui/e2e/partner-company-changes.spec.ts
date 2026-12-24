import type { Page, Route } from '@playwright/test';
import { expect, test } from './a11ylint';

// A partner company changed or withdrawn in the Administration (FR-603, #867), against the mock of e2e/foundry-api.yaml: Nadia
// changes the administrator of Lumen Bank, is told what is refused, reads the journal, and withdraws the company in a window that
// says how many APIs it loses; Marc, at the former address of its portal, is led to the new one. The scenarios are
// tests/Foundry.UnitTest/DeclaredPartners/partner-company-changes.feature, the access cut on two replicas
// tests/Foundry.IntegrationTest/Api/PartnerCompanyChangesTest.cs. The mock is stateless: what Foundry holds is kept by the test,
// in the browser. The mock serves English labels only.

const LUMEN = {
  company: 'lumen-bank', name: 'Lumen Bank', address: 'lumen-bank', issuer: 'https://login.lumenbank.example', administrator: 'marc.roy@lumenbank.example',
  declaredBy: 'Nadia', declaredAt: '2027-01-06T10:00:00Z', changedBy: null as string | null, changedAt: null as string | null, revision: 'd1' as string | null, openApis: 1
};
const NORDA = {
  company: 'norda-bank', name: 'Norda Bank', address: 'norda-bank', issuer: 'https://id.nordabank.example', administrator: null,
  declaredBy: null, declaredAt: null, changedBy: null, changedAt: null, revision: null, openApis: 0
};
const DECLARED = { by: 'Nadia', at: '2027-01-06T10:00:00Z', company: 'Lumen Bank', kind: 'declaration', changes: [] };
const CHANGED = {
  by: 'Nadia', at: '2027-02-03T10:00:00Z', company: 'Lumen Bank', kind: 'change',
  changes: [{ subject: 'administrator', from: 'marc.roy@lumenbank.example', to: 'lea.martin@lumenbank.example' }]
};
const WITHDRAWN = { by: 'Nadia', at: '2027-02-10T10:00:00Z', company: 'Lumen Bank', kind: 'withdrawal', changes: [] };

const refusal = (route: Route, status: number, reason: string, parameters: string[]) => route.fulfill({
  status, contentType: 'application/problem+json', json: { title: 'Conflict', status, detail: reason, reason, parameters }
});

const companies = (page: Page) => page.getByRole('region', { name: 'Partner companies' });
const row = (page: Page, name: RegExp) => companies(page).getByRole('row', { name });

// What Foundry holds: Lumen Bank declared and Norda Bank seeded, until Nadia decides otherwise.
async function foundryHolding(page: Page, answer: (route: Route) => Promise<void> | null) {
  let held = { companies: [LUMEN, NORDA] as object[], decisions: [DECLARED] as object[] };
  await page.route(/\/api\/admin\/partner-companies(\/[^/]+)?$|\/api\/admin\/partner-companies\/[^/]+\?/, async route => {
    const refused = answer(route);
    if (refused) {
      return refused;
    }
    const method = route.request().method();
    if (method === 'PUT') {
      const { administrator } = route.request().postDataJSON() as { administrator: string };
      held = { companies: [{ ...LUMEN, administrator, changedBy: 'Nadia', changedAt: CHANGED.at, revision: 'd2' }, NORDA], decisions: [CHANGED, DECLARED] };
    }
    if (method === 'DELETE') {
      held = { companies: [NORDA], decisions: [WITHDRAWN, ...held.decisions] };
    }
    return route.fulfill({ json: held });
  });
}

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('a partner company changed or withdrawn', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1100 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_S6_Nadia change l'administrateur de Lumen Bank, la ligne et le journal le disent (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await foundryHolding(page, () => null);
      await page.goto('/#admin');
      await row(page, /Lumen Bank/).getByRole('button', { name: 'Change' }).click();
      const form = companies(page).getByRole('form', { name: 'Change Lumen Bank' });
      await expect(form.getByRole('textbox', { name: 'Name of the company' })).toBeFocused();
      await expect(form.getByRole('textbox', { name: 'Address of the portal' })).toHaveValue('lumen-bank');
      await expect(form.getByRole('textbox', { name: 'Address of the issuer' })).toHaveValue('https://login.lumenbank.example');
      await form.getByRole('textbox', { name: 'E-mail of the administrator' }).fill('lea.martin@lumenbank.example');
      await companies(page).screenshot({ path: `e2e-captures/partner-changes-form-${name}.png` });
      const sent = page.waitForRequest(request => request.method() === 'PUT');
      await page.keyboard.press('Enter');

      expect((await sent).postDataJSON()).toEqual({
        name: 'Lumen Bank', address: 'lumen-bank', issuer: 'https://login.lumenbank.example', administrator: 'lea.martin@lumenbank.example', revision: 'd1'
      });
      await expect(row(page, /Lumen Bank/)).toContainText('changed by Nadia on 2027-02-03');
      await expect(row(page, /Lumen Bank/)).toContainText('lea.martin@lumenbank.example');
      await expect(row(page, /Lumen Bank/).getByRole('button', { name: 'Change' })).toBeFocused();
      await expect(companies(page).getByRole('list', { name: 'Journal of the partner companies' }).getByRole('listitem')).toHaveText([
        'Nadia · 2027-02-03 · Lumen Bank · administrator: marc.roy@lumenbank.example → lea.martin@lumenbank.example',
        'Nadia · 2027-01-06 · Lumen Bank · declaration'
      ]);
      await companies(page).screenshot({ path: `e2e-captures/partner-changes-journal-${name}.png` });
    });

    test(`S4_S6_Nadia retire Lumen Bank au clavier, dans une fenêtre qui dit ce qu'elle perd (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await foundryHolding(page, () => null);
      await page.goto('/#admin');
      const withdraw = row(page, /Lumen Bank/).getByRole('button', { name: 'Withdraw' });
      await withdraw.click();
      const confirmation = page.getByRole('dialog', { name: 'Withdraw Lumen Bank' });
      await expect(confirmation).toContainText('Lumen Bank loses access to 1 API');
      await expect(confirmation.getByRole('button', { name: 'Cancel' })).toBeFocused();
      await page.screenshot({ path: `e2e-captures/partner-changes-withdraw-${name}.png` });
      await page.keyboard.press('Escape');
      await expect(confirmation).toHaveCount(0);
      await expect(withdraw).toBeFocused();

      await page.keyboard.press('Enter');
      await expect(confirmation.getByRole('button', { name: 'Cancel' })).toBeFocused();
      await page.keyboard.press('Tab');
      await expect(confirmation.getByRole('button', { name: 'Withdraw Lumen Bank' })).toBeFocused();
      const sent = page.waitForRequest(request => request.method() === 'DELETE');
      await page.keyboard.press('Enter');

      expect(new URL((await sent).url()).search).toBe('?revision=d1');
      await expect(confirmation).toHaveCount(0);
      await expect(row(page, /Lumen Bank/)).toHaveCount(0);
      await expect(companies(page).getByRole('heading', { name: 'Partner companies', exact: true })).toBeFocused();
      await expect(companies(page).getByRole('listitem').first()).toHaveText('Nadia · 2027-02-10 · Lumen Bank · withdrawal');
    });
  }

  test('S3_S13_un refus se lit dans la fiche, qui garde ce que Nadia a écrit', async ({ page }) => {
    await foundryHolding(page, route => route.request().method() === 'PUT' ? refusal(route, 409, 'PartnerIssuerTaken', ['Norda Bank']) : null);
    await page.goto('/#admin');
    await row(page, /Lumen Bank/).getByRole('button', { name: 'Change' }).click();
    const form = companies(page).getByRole('form', { name: 'Change Lumen Bank' });
    await form.getByRole('textbox', { name: 'Address of the issuer' }).fill('https://id.nordabank.example');
    await form.getByRole('button', { name: 'Save' }).click();
    await expect(form.getByRole('alert')).toHaveText('This issuer is already the one of Norda Bank');
    const issuer = form.getByRole('textbox', { name: 'Address of the issuer' });
    await expect(issuer).toHaveValue('https://id.nordabank.example');
    await expect(issuer).toHaveAccessibleDescription(/This issuer is already the one of Norda Bank$/);
    await expect(form.getByRole('textbox', { name: 'E-mail of the administrator' })).toHaveAccessibleDescription(/the group partner:lumen-bank/);
    await page.keyboard.press('Escape');
    await expect(form).toHaveCount(0);
    await expect(row(page, /Lumen Bank/)).toContainText('https://login.lumenbank.example');
  });

  test('S13_un retrait refusé se lit dans la fenêtre', async ({ page }) => {
    await foundryHolding(page, route => route.request().method() === 'DELETE' ? refusal(route, 409, 'PartnerCompanyChanged', ['Lumen Bank']) : null);
    await page.goto('/#admin');
    await row(page, /Lumen Bank/).getByRole('button', { name: 'Withdraw' }).click();
    const confirmation = page.getByRole('dialog', { name: 'Withdraw Lumen Bank' });
    await confirmation.getByRole('button', { name: 'Withdraw Lumen Bank' }).click();
    await expect(confirmation.getByRole('alert')).toHaveText('Lumen Bank has changed since you read it: read it again, then start over');
  });

  test('S8_Norda Bank, amorcée par les réglages, n\'offre ni « Modifier » ni « Retirer »', async ({ page }) => {
    await page.goto('/#admin');
    await expect(row(page, /Norda Bank/)).toContainText('seeded by the settings of the platform');
    await expect(row(page, /Norda Bank/).getByRole('button')).toHaveCount(0);
  });

  test('S10_l\'ancienne adresse du portail mène à la nouvelle', async ({ page }) => {
    await page.route('**/bff/user', route => route.fulfill({ status: 401, body: '' }));
    await page.route('**/api/partner/portals/**', route => route.fulfill({
      json: { company: 'lumen-bank', name: 'Lumen Bank', address: 'lumen-group', signIn: '/bff/partners/lumen-bank/login' }
    }));
    await page.goto('/#portal/lumen-bank');
    await expect(page.getByRole('link', { name: 'Sign in with Lumen Bank' })).toBeVisible();
    await expect(page).toHaveURL(/#portal\/lumen-group$/);
  });
});
