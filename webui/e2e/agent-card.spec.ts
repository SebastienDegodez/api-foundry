import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The tab « Agent » of the page of an API, against the mock of e2e/foundry-api.yaml: an agent serves acme-payments, whose last file is to
// correct; none serves acme-orders. The scenarios are tests/Foundry.UnitTest/AgentCards/agent-cards.feature; Foundry reads the
// repositories, so this journey checks what the page makes of what it answers. The mock serves English labels only.

async function openApi(page: Page, name: string) {
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name, exact: true }).click();
  await expect(page.getByRole('tab', { name: 'Operations' })).toBeVisible();
}

test.describe('the agent of an API', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test("S1_La page de l'API montre l'agent, ses compétences, ses adresses et son authentification (AC-01, AC-02, AC-03)", async ({ page }) => {
    await openApi(page, 'acme-payments');
    await page.getByRole('tab', { name: 'Agent' }).click();

    const agent = page.getByRole('article', { name: 'Refunds agent' });
    await expect(agent).toContainText('Declared by payments-team. Foundry checks the form of the card and never calls the agent. Card changed on 2026-12-20.');
    await expect(agent.getByRole('list', { name: 'What it can do' }).getByRole('listitem')).toHaveCount(2);
    await expect(agent.getByRole('list', { name: 'Where to reach it' })).toContainText('https://refunds.acme.example/agent JSONRPC, version 1.0');
    await expect(agent.getByRole('list', { name: 'How to prove who you are' })).toContainText('company OpenID Connect: https://login.acme.example');
    const refused = page.getByRole('region', { name: 'Card not published: agent-card.json' });
    await expect(refused).toContainText('The last valid card stays shown below.');
    await expect(refused.getByRole('listitem').first()).toHaveText('skills[1].tags: a list with at least one element is expected.');
    await page.screenshot({ path: 'e2e-captures/agent-card-light.png', fullPage: true });
    await inDarkColours(page);
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/agent-card-dark.png', fullPage: true });
  });

  test("S1_Marc trouve l'agent par sa compétence dans la recherche, et arrive sur sa carte (AC-05)", async ({ page }) => {
    await page.goto('/');
    await page.getByRole('search').getByRole('combobox').fill('refund');
    const skill = page.getByRole('option', { name: 'Refund a payment · acme-payments Skill' });
    await expect(skill).toBeVisible();
    await page.screenshot({ path: 'e2e-captures/agent-search-light.png' });
    await inDarkColours(page);
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.getByRole('search').getByRole('combobox').fill('refund');
    await expect(skill).toBeVisible();
    await page.screenshot({ path: 'e2e-captures/agent-search-dark.png' });
    await skill.click();

    await expect(page.getByRole('tab', { name: 'Agent', selected: true })).toBeVisible();
    await expect(page.getByRole('article', { name: 'Refunds agent' })).toBeVisible();
  });

  test('S16_Une API sans carte ne signale rien (AC-05)', async ({ page }) => {
    const answered = page.waitForResponse(response => response.url().endsWith('/api/portal/apis/acme-orders/agent-card'));
    await openApi(page, 'acme-orders');
    await answered;

    await expect(page.getByRole('tab', { name: 'Examples' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Agent' })).toHaveCount(0);
  });
});
