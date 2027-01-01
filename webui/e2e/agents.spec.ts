import { expect, test, type Locator, type Page } from '@playwright/test';
import { openAgents } from './topBar';

// The page « Connecter un agent » of the portal (EP-002-S03, #548, FR-206, NFR-04), against the Microcks mock of
// e2e/foundry-api.yaml: AC-01 and the criteria of its mock-up in a real browser. The web UI has no Gherkin runner: this
// journey is the acceptance test of the scenario below.
//
//   @AC-01 @AC-maquette-1 @AC-maquette-2 @visual @happy-path (#548), @AC-03 (#549)
//   Scenario: S1_Karim lit l'adresse d'API Foundry MCP, la connexion par flux d'autorisation et les accès de son agent
//     Given Karim, membre de l'équipe « checkout-team », sur le portail
//     When il ouvre « Connecter un agent » depuis la barre du haut
//     Then la page affiche l'adresse d'API Foundry MCP, à copier, et la connexion par flux d'autorisation
//     And elle liste les accès de l'agent : « Team context: checkout-team » et « catalogue reading »
//     And elle liste les outils search_apis, get_operation, get_changes, get_guide, get_agent_card, get_contract_text, get_contract_score, score_contract et get_team_context, en lecture, propose_contract_change, dont une personne relit chaque proposition, ceux qui administrent ce que Karim a donné, et ce qui est aussi disponible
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

// Every element is found by its role and accessible name, then by its text (RGAA): no CSS selector.
const companyEntries = (page: Page) => page.getByRole('navigation', { name: 'Company' }).getByRole('button');
const agents = (page: Page) => page.getByRole('region', { name: 'Connect an AI agent' });
const list = (scope: Locator, name: string) => scope.getByRole('list', { name }).getByRole('listitem');

test.describe('the page for agents', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_Karim lit l'adresse d'API Foundry MCP, la connexion par flux d'autorisation et les accès de son agent (${name})`, async ({ page }) => {
      await chooseTheme(page, theme);
      await page.goto('/#catalogue');
      await expect(page.getByRole('region', { name: 'API catalogue' })).toBeVisible();

      await openAgents(page);

      await expect(companyEntries(page).filter({ hasText: 'Connect an agent' })).toHaveAttribute('aria-current', 'page');
      await expect(agents(page).getByRole('heading', { level: 2 })).toHaveText('Connect an AI agent');
      const server = agents(page).getByRole('article', { name: 'MCP server' });
      await expect(server.getByText(ADDRESS, { exact: true })).toBeVisible();
      await expect(server.getByRole('button', { name: 'Copy' })).toBeVisible();
      const steps = list(server, 'Connection');
      await expect(steps).toHaveCount(3);
      await expect(steps.first().getByText(`claude mcp add --transport http api-foundry ${ADDRESS}`)).toBeVisible();
      await expect(steps.nth(1)).toContainText('you sign in, choose the team space and consent');
      await expect(list(server, 'Access')).toHaveText(['Team context: checkout-team', 'catalogue reading', 'proposals under review']);
      await expect(list(server, 'Also available')).toHaveText([
        'Catalogue index for agents (llms.txt)',
        'Markdown context of each API, on its page'
      ]);
      const tools = agents(page).getByRole('article', { name: 'Tools exposed to the agent' });
      await expect(tools.getByText('17 tools · read only unless stated')).toBeVisible();
      const rows = tools.getByRole('table').getByRole('row');
      await expect(rows).toHaveCount(18);
      await expect(rows.nth(1).getByRole('cell')).toHaveText(['search_apis', 'Finds an API of the catalogue by need, field, argument, type, message, team or skill of its agent, with its team, its version, the status of its contract and its dated contract / traffic divergences.', 'read']);
      await expect(rows.nth(2).getByRole('cell')).toHaveText(['get_operation', 'Reads one operation of an API: its fields, their rules, its reviewed examples, the address of its mock and its traffic as dated counts. For an Events API: the channel, its messages, their examples and where to listen to them. For a GraphQL API: the arguments, the fields, the examples of the mock and the call to copy. For a gRPC service: the messages of the method, their fields with their number, its streams, the examples of the mock, its address and the call to copy.', 'read']);
      await expect(rows.nth(3).getByRole('cell')).toHaveText(['get_changes', 'Reads what changed in an API since a version: each change with its classification, and the migration guide its owner team published.', 'read']);
      await expect(rows.nth(4).getByRole('cell')).toHaveText(['get_guide', 'Reads the guides a team wrote for its API: their list, or the text of one of them.', 'read']);
      await expect(rows.nth(5).getByRole('cell')).toHaveText(['get_agent_card', 'Reads the card of the agent that serves an API, as its team wrote it: what it can do, where to reach it and how to prove who you are.', 'read']);
      await expect(rows.nth(6).getByRole('cell')).toHaveText(['get_contract_text', 'Reads the text of the contract of an API, part by part and without its comments, to propose an exact change of it.', 'read']);
      await expect(rows.nth(7).getByRole('cell')).toHaveText(['get_contract_score', 'Reads the points of the contract of an API, for the agents and for the humans, with their status; and, for its owner team, what to correct to earn more.', 'read']);
      await expect(rows.nth(8).getByRole('cell')).toHaveText(['score_contract', 'Counts the points of a contract your agent has corrected, before you import it: the same grid and the same corrections. Nothing is kept.', 'read']);
      await expect(rows.nth(9).getByRole('cell')).toHaveText(['get_team_context', "Reads the dictionaries, the memory, the rules and the skills of the team space you connected the agent for, never another team's.", 'read']);
      await expect(rows.nth(10).getByRole('cell')).toHaveText(['propose_contract_change', 'Proposes an exact change of the contract of an API to the team that owns it, with its reason. Nothing changes until a person of that team decides.', 'human review']);
      await expect(rows.nth(11).getByRole('cell')).toHaveText(['get_api_visibility', 'Reads who may see the API you gave it to administer, and who decided it.', 'read']);
      await expect(rows.nth(12).getByRole('cell')).toHaveText(['change_api_visibility', 'Makes the API you gave it to administer internal or private, never public.', 'changes, by a right given']);
      await expect(rows.nth(13).getByRole('cell')).toHaveText(['get_api_calendar', 'Reads which version replaces another in the API you gave it to administer, and until when the old one is served.', 'read']);
      await expect(rows.nth(14).getByRole('cell')).toHaveText(['announce_service_end', 'Announces the last day the old version of the API you gave it to administer is served.', 'changes, by a right given']);
      await expect(rows.nth(15).getByRole('cell')).toHaveText(['get_space_roles', 'Reads who has a role in your team space, when you gave it the roles to administer.', 'read']);
      await expect(rows.nth(16).getByRole('cell')).toHaveText(['give_space_role', 'Gives a person or a group a role in your team space, when you gave it the roles to administer.', 'changes, by a right given']);
      await expect(rows.nth(17).getByRole('cell')).toHaveText(['withdraw_space_role', 'Withdraws the role of a person or a group in your team space, when you gave it the roles to administer.', 'changes, by a right given']);
      const cli = agents(page).getByRole('article', { name: 'The CLI of your APIs' });
      await expect(cli.getByText(/^foundry agent-doc \S+$/)).toBeVisible();
      await expect(cli.getByRole('button', { name: 'Copy the agent-doc command' })).toBeVisible();
      const text = await agents(page).innerText();
      expect(text).not.toMatch(/eyJ[A-Za-z0-9_-]+\./);
      expect(text.replace('No token nor secret is in it.', '')).not.toMatch(/secret/i);
      expect(await page.evaluate(() => document.documentElement.dataset.theme)).toBe(theme);
      await page.screenshot({ path: `e2e-captures/agents-${name}.png`, fullPage: true });
    });
  }
});
