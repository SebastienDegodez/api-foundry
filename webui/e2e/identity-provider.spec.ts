import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « Identity provider » zone of the Administration (A1.7), against the Microcks mock of e2e/foundry-api.yaml: Nadia reads the provider and what
// it sends for her.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 1000 } });

const zone = (page: Page) => page.getByRole('region', { name: 'Identity provider', exact: true });

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`AC-01, AC-02: Nadia reads the provider, and the groups it sends for her (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await page.goto('/#admin');
    await expect(zone(page).getByRole('definition')).toHaveText([
      'OIDC', 'https://id.acme.example/realms/acme', '7c1e0b52-93d4-4b1f-8a55-1f6f0f2f9d10', 'Nadia Platform', 'nadia@acme.example'
    ]);
    await expect(zone(page).getByRole('list', { name: 'Groups' }).getByRole('listitem')).toHaveText(['foundry-admins', 'GRP-SEC-PAY-0042']);
    await expect(zone(page).getByRole('button')).toHaveCount(0);
    await zone(page).screenshot({ path: `e2e-captures/identity-provider-${name}.png` });
  });
}

test('AC-03: at GitHub, Nadia reads the admitted organisations and her teams', async ({ page }) => {
  await page.route('**/api/admin/identity-provider', route => route.fulfill({
    json: {
      provider: { kind: 'github', address: 'https://github.com/', organisations: ['acme', 'partners'] },
      person: { id: '4242', name: 'Nadia Platform', email: 'nadia@acme.example', groups: ['acme/platform', 'acme/payments'] }
    }
  }));
  await page.goto('/#admin');
  await expect(zone(page).getByRole('definition').nth(2)).toHaveText('acme, partners');
  await expect(zone(page).getByRole('listitem')).toHaveText(['acme/platform', 'acme/payments']);
  await zone(page).screenshot({ path: 'e2e-captures/identity-provider-github.png' });
});
