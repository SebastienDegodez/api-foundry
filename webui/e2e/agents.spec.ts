import { expect, test, type Page } from '@playwright/test';

// The page « Pour les agents » of the portal (EP-002-S03, #548, FR-206, NFR-04), against the Microcks mock of
// e2e/foundry-api.yaml: AC-01 and the criteria of its mock-up in a real browser. The web UI has no Gherkin runner: this
// journey is the acceptance test of the scenario below.
//
//   @AC-01 @AC-maquette-1 @AC-maquette-2 @visual @happy-path
//   Scenario: S1_Karim lit l'adresse d'API Foundry MCP, la connexion par flux d'autorisation et les accès de son agent
//     Given Karim, membre de l'équipe « checkout-team », sur le portail
//     When il ouvre « Pour les agents » depuis la barre du haut
//     Then la page affiche l'adresse d'API Foundry MCP, à copier, et la connexion par flux d'autorisation
//     And elle liste les accès de l'agent : « checkout-team » et « catalogue reading »
//     And elle liste l'outil search_apis, en lecture, et ce qui est aussi disponible
//     And aucun jeton ni secret n'est affiché
//
// The mock serves English labels only. The captures go to e2e-captures/, in Paper and Deep Ink.

const ADDRESS = 'https://foundry.acme.local/mcp/api-foundry/catalogue';
const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

const chooseTheme = (page: Page, theme: string) =>
  page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);

const topBar = (page: Page) => page.locator('microcks-foundry header.top-bar');
const portalEntries = (page: Page) => topBar(page).getByRole('navigation', { name: 'Portal' }).getByRole('button');
const agents = (page: Page) => page.locator('#agents');

test.describe('the page for agents', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_Karim lit l'adresse d'API Foundry MCP, la connexion par flux d'autorisation et les accès de son agent (${name})`, async ({ page }) => {
      await chooseTheme(page, theme);
      await page.goto('/#catalogue');
      await expect(page.locator('#catalogue')).toBeVisible();

      await portalEntries(page).filter({ hasText: 'For agents' }).click();

      await expect(portalEntries(page).filter({ hasText: 'For agents' })).toHaveAttribute('aria-current', 'page');
      await expect(agents(page).getByRole('heading', { level: 2 })).toHaveText('Connect an AI agent');
      const server = agents(page).locator('.server');
      await expect(server.locator('code.address')).toHaveText(ADDRESS);
      await expect(server.getByRole('button', { name: 'Copy' })).toBeVisible();
      await expect(server.locator('ol.steps > li')).toHaveCount(3);
      await expect(server.locator('ol.steps code')).toHaveText(`claude mcp add --transport http api-foundry ${ADDRESS}`);
      await expect(server.locator('ol.steps > li').nth(1)).toContainText('you sign in, choose the team space and consent');
      await expect(server.locator('ul.pills > li')).toHaveText(['checkout-team', 'catalogue reading']);
      await expect(server.locator('ul.also > li')).toHaveText([
        'Catalogue index for agents (llms.txt)',
        'Markdown context of each API, on its page'
      ]);
      const tools = agents(page).locator('.tools');
      await expect(tools.locator('.count')).toHaveText('1 tool · read only unless stated');
      await expect(tools.locator('tbody tr')).toHaveCount(1);
      await expect(tools.locator('tbody tr td').first()).toHaveText('search_apis');
      await expect(tools.locator('tbody tr td').last()).toHaveText('read');
      const text = await agents(page).innerText();
      expect(text).not.toMatch(/eyJ[A-Za-z0-9_-]+\./);
      expect(text).not.toMatch(/secret/i);
      await expect(page.getByRole('navigation', { name: 'Screens' })).toHaveCount(0);
      await expect(page.locator('html')).toHaveAttribute('data-theme', theme);
      await page.screenshot({ path: `e2e-captures/agents-${name}.png`, fullPage: true });
    });
  }
});
