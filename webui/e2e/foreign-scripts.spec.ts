import { expect, test } from './a11ylint';
import { NADIA, signedInAs } from './signedInPage';
import { accountButton } from './topBar';

// The page runs no script but Foundry's own (PRD-access A1.5): even a script that reached the page, written in it or
// called from another site, is refused by the browser. The journeys run under the policy Foundry serves (vite.config.ts).

test('the browser refuses a script written in the page and one of another site, and the page goes on', async ({ page }) => {
  await signedInAs(page, NADIA);
  const called: string[] = [];
  await page.route('https://elsewhere.example/**', route => {
    called.push(route.request().url());
    return route.fulfill({ contentType: 'text/javascript', body: 'document.title = "taken over";' });
  });
  await page.goto('/');
  await expect(accountButton(page)).toBeVisible();

  const refused = await page.evaluate(async () => {
    const violations: string[] = [];
    document.addEventListener('securitypolicyviolation', violation => violations.push(violation.blockedURI));
    const written = document.createElement('script');
    written.textContent = 'document.title = "taken over";';
    const foreign = document.createElement('script');
    foreign.src = 'https://elsewhere.example/script.js';
    const answered = new Promise(resolve => {
      foreign.onerror = resolve;
      foreign.onload = resolve;
    });
    document.body.append(written, foreign);
    await answered;
    written.remove();
    foreign.remove();
    return violations;
  });

  expect(refused).toEqual(['inline', 'https://elsewhere.example/script.js']);
  expect(called).toEqual([]);
  await expect(page).toHaveTitle('Catalogue · API Foundry');
  await expect(page.getByRole('navigation', { name: 'Screens' })).toBeVisible();
});
