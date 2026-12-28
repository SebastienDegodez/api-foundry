import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The tab « SDK » of the page of an API (EP-004-S02, FR-401, FR-410, FR-411), against the mock of e2e/foundry-api.yaml:
// acme-payments, whose mock is at
// https://microcks.acme.internal/rest/acme-payments/2.3.0, and Kiota as Foundry pins it, proved in .NET, Python and Java,
// with its packages in its eight languages. No
// package of the API is published: the panel gives the command of the command line that has Kiota generate the typed
// client in the person's repository. The scenarios are tests/Foundry.UnitTest/ClientGeneration/api-client-generation.feature
// and the generation itself, up to the Native AOT binary calling the mock, is tests/Foundry.IntegrationTest/Cli/
// ClientGenerateTests.cs; this journey checks that the panel shows what Foundry answers, as the mock-up draws it, and
// copies the command as it is. Since EP-004-S03 it also says where the code comes from (the dated audit and divergences
// of the API, Kiota proved on order-api-1.3 with its 12 verified examples) and how many examples of the API were verified on
// its mock. Since EP-007 it lists the SDK repository of the API: offered to its owner team, whose click
// opens the pull request of its initialisation, then linked; once merged, up to date or
// its regeneration in review or expected. Each
// language is chosen by its card, which says how far Kiota has brought it and whether Foundry proved it. The mock serves English labels
// only.

const sdk = (page: Page) => page.getByRole('region', { name: 'SDK', exact: true });

async function openPageOfPayments(page: Page, first = 'C#') {
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name: 'acme-payments', exact: true }).click();
  await page.getByRole('tab', { name: 'SDK', exact: true }).click();
  await expect(sdk(page).getByRole('heading', { name: `Call acme-payments in ${first}` })).toBeVisible();
}

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('the SDK panel of an API', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`Karim lit comment générer le client .NET typé d'acme-payments avec Kiota, sans paquet à installer (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openPageOfPayments(page);

      const languages = sdk(page).getByRole('list', { name: 'Languages of the typed client' });
      await expect(languages.getByRole('listitem')).toHaveText([
        'C#Proved by Foundry',
        'JavaProved by Foundry',
        'PythonProved by Foundry',
        'TypeScriptPreview in Kiota Not proved by Foundry yet',
        'GoNot proved by Foundry yet',
        'PHPNot proved by Foundry yet',
        'RubyPreview in Kiota Not proved by Foundry yet',
        'DartExperimental in Kiota Not proved by Foundry yet',
      ]);
      await expect(languages.getByRole('button', { pressed: true })).toHaveText('C#');
      await expect(sdk(page).getByRole('group', { name: 'Generation command', exact: true }).getByRole('code')).toHaveText('foundry client generate acme-payments --lang csharp');
      // EP-004-S04 AC-05: beside it, the command of the operations used, refunds.create as example, described by what to replace.
      const operations = sdk(page).getByRole('group', { name: 'Generation command of the operations you call' });
      await expect(operations.getByRole('code')).toHaveText('foundry client generate acme-payments --ops refunds.create --lang csharp');
      await expect(operations).toHaveAccessibleDescription('Replace refunds.create with the operations you call');
      await expect(sdk(page).getByText('dotnet add package acme', { exact: false })).toHaveCount(0);
      await expect(sdk(page).getByText('Microsoft.Kiota.Bundle 2.2.0')).toBeVisible();
      await expect(sdk(page).getByText('// Aims at the mock of the API by default: https://microcks.acme.internal/rest/acme-payments/2.3.0')).toBeVisible();
      await expect(sdk(page).getByText('var client = new AcmePaymentsClient(adapter);')).toBeVisible();

      const origin = sdk(page).getByRole('region', { name: 'Where this client comes from' });
      await expect(origin.getByRole('definition')).toHaveText([
        'v2.3.0, in force',
        'audit: 2 errors, 5 warnings · audited on 2026-12-09 at 10:20',
        '0 contract / traffic divergences · verified 2 h ago',
        'Kiota 1.40.0',
        'proved on 2026-12-08 on order-api-1.3 (12 verified examples)',
        'the ones you use',
        'on demand, in your repository',
        'follows the contract\'s',
      ]);
      const checked = sdk(page).getByRole('region', { name: 'Checked before release' });
      await expect(checked.getByText('3 examples of the API verified on its mock')).toBeVisible();
      // EP-007 AC-01: the .NET SDK repository an administrator gave to Foundry, to initialise, offered to its owner team.
      const repository = sdk(page).getByRole('region', { name: 'SDK repository' });
      await expect(repository.getByRole('listitem')).toHaveText('.NET · to initialise payments-team/acme-payments-sdk-dotnet (new window)Initialise the .NET repository');
      await expect(repository.getByRole('link', { name: 'payments-team/acme-payments-sdk-dotnet (new window)' }))
        .toHaveAttribute('href', 'https://github.com/payments-team/acme-payments-sdk-dotnet');
      await expect(checked.getByText('not verified')).toHaveCount(0);
      await expect(checked.getByRole('listitem')).toHaveCount(3);

      await sdk(page).scrollIntoViewIfNeeded();
      await sdk(page).screenshot({ path: `e2e-captures/sdk-${name}.png` });
    });
  }

  test('Une API sans exemple vérifié est signalée non vérifiée, et une preuve ancienne le dit (EP-004-S03 AC-05, Q2)', async ({ page }) => {
    await page.route('**/api/portal/catalogue**', async route => {
      const response = await route.fetch();
      const catalogue = await response.json();
      catalogue.apis = catalogue.apis.map((api: { name: string }) =>
        api.name === 'acme-payments' ? { ...api, examples: { reviewed: 0, deliveredAt: null, verified: 0, verifiedAt: null } } : api);
      await route.fulfill({ response, json: catalogue });
    });
    await page.route('**/api/portal/client-generator', async route => {
      const response = await route.fetch();
      const generator = await response.json();
      const languages = generator.languages.map((found: { proof?: object }) => ({ ...found, proof: found.proof && { ...found.proof, stale: true } }));
      await route.fulfill({ response, json: { ...generator, languages } });
    });
    await openPageOfPayments(page);

    const checked = sdk(page).getByRole('region', { name: 'Checked before release' });
    await expect(checked.getByText('0 example of the API verified on its mock')).toBeVisible();
    await expect(checked.getByText('not verified', { exact: true })).toBeVisible();
    const origin = sdk(page).getByRole('region', { name: 'Where this client comes from' });
    await expect(origin.getByText('proved on 2026-12-08 on order-api-1.3 (12 verified examples) · old')).toBeVisible();
  });

  const DELIVERED = [
    { story: 'EP-004-S20', title: 'Python', language: 'python', proved: 'proved on 2026-12-07 on order-api-1.3 (12 verified examples)',
      packages: 'Kiota packages to install in the Python project' },
    { story: 'EP-004-S22', title: 'Java', language: 'java', proved: 'proved on 2026-12-09 on order-api-1.3 (12 verified examples)',
      packages: 'Kiota dependencies to declare in Maven or Gradle (groupId:artifactId:version)' },
  ];

  for (const { story, title, language, proved, packages } of DELIVERED) {
    for (const { theme, name } of THEMES) {
      test(`Karim choisit ${title}, éprouvé, et copie la commande de refunds.create (${story} AC-02) (${name})`, async ({ page, context }) => {
        await context.grantPermissions(['clipboard-read', 'clipboard-write']);
        await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
        await openPageOfPayments(page);

        await sdk(page).getByRole('button', { name: title, exact: true }).click();

        await expect(sdk(page).getByRole('button', { pressed: true })).toHaveText(title);
        await expect(sdk(page).getByRole('heading', { name: `Call acme-payments in ${title}` })).toBeVisible();
        await expect(sdk(page).getByRole('region', { name: 'Where this client comes from' }).getByText(proved)).toBeVisible();
        if (language === 'python') {
          const install = sdk(page).getByRole('group', { name: packages });
          await expect(install.getByRole('code')).toHaveText(/^pip install (microsoft-kiota-[a-z-]+==[\d.]+ ?)+$/);
          await install.getByRole('button', { name: 'Copy the install command' }).click();
          expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(await install.getByRole('code').textContent());
        } else {
          await expect(sdk(page).getByRole('list', { name: packages }).getByText(/^com\.microsoft\.kiota:microsoft-kiota-bundle:[\d.]+$/)).toBeVisible();
        }
        await sdk(page).getByRole('button', { name: 'Copy the command with --ops' }).click();
        await expect(sdk(page).getByRole('status')).toHaveText('Command copied');
        expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(`foundry client generate acme-payments --ops refunds.create --lang ${language}`);
        await sdk(page).screenshot({ path: `e2e-captures/sdk-${language}-${name}.png` });
      });
    }
  }

  const OFFERED = [
    { title: 'TypeScript', language: 'typescript', maturity: 'Preview in Kiota', install: /^npm install @microsoft\/kiota-[a-z-]+@\S+( @microsoft\/kiota-[a-z-]+@\S+)*$/ },
    { title: 'Go', language: 'go', maturity: null, install: /^go get github\.com\/microsoft\/kiota-[a-z-]+@v\S+( github\.com\/microsoft\/kiota-[a-z-]+@v\S+)*$/ },
    { title: 'Dart', language: 'dart', maturity: 'Experimental in Kiota', install: /^dart pub add microsoft_kiota_[a-z_]+:\S+( microsoft_kiota_[a-z_]+:\S+)*$/ },
  ];

  for (const { title, language, maturity, install } of OFFERED) {
    for (const { theme, name } of THEMES) {
      test(`Karim choisit ${title}, pas encore éprouvé : la page le dit, et la commande est là (AC-03, AC-04) (${name})`, async ({ page }) => {
        await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
        await openPageOfPayments(page);
        const card = sdk(page).getByRole('list', { name: 'Languages of the typed client' }).getByRole('listitem').filter({ hasText: title });
        await expect(card.getByText('Not proved by Foundry yet')).toBeVisible();
        await expect(card.getByText('in Kiota')).toHaveText(maturity ? [maturity] : []);

        await card.getByRole('button', { name: title, exact: true }).click();

        await expect(sdk(page).getByRole('group', { name: 'Generation command', exact: true }).getByRole('code')).toHaveText(`foundry client generate acme-payments --lang ${language}`);
        await expect(sdk(page).getByRole('group', { name: 'Kiota packages' }).getByRole('code')).toHaveText(install);
        await expect(sdk(page).getByRole('region', { name: 'Where this client comes from' }).getByText('not proved yet')).toBeVisible();
        await expect(sdk(page).getByRole('region', { name: 'Checked before release' }).getByText('Not proved by Foundry yet: try your calls on the mock before you release')).toBeVisible();
        await expect(sdk(page).getByText(/calls the mock/)).toHaveCount(0);
        await sdk(page).screenshot({ path: `e2e-captures/sdk-${language}-${name}.png` });
      });
    }
  }

  for (const { theme, name } of THEMES) {
    test(`Karim ne voit que les langages de l'entreprise, dans leur ordre (AC-02) (${name})`, async ({ page }) => {
      await page.route('**/api/portal/client-generator', async route => {
        const response = await route.fetch();
        const generator = await response.json();
        const languages = ['typescript', 'csharp'].map(offered => generator.languages.find((found: { language: string }) => found.language === offered));
        await route.fulfill({ response, json: { ...generator, languages } });
      });
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openPageOfPayments(page, 'TypeScript');

      const languages = sdk(page).getByRole('list', { name: 'Languages of the typed client' });
      await expect(languages.getByRole('button')).toHaveText(['TypeScript', 'C#']);
      await expect(languages.getByRole('button', { pressed: true })).toHaveText('TypeScript');
      await expect(sdk(page).getByRole('group', { name: 'Generation command', exact: true }).getByRole('code')).toHaveText('foundry client generate acme-payments --lang typescript');
      await sdk(page).screenshot({ path: `e2e-captures/sdk-offered-${name}.png` });
    });
  }

  test('Karim copie la commande de génération telle quelle', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    await openPageOfPayments(page);

    await sdk(page).getByRole('button', { name: 'Copy the command', exact: true }).click();

    await expect(sdk(page).getByRole('status')).toHaveText('Command copied');
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe('foundry client generate acme-payments --lang csharp');
  });

  test('Karim copie la commande des seules opérations qu\'il appelle (EP-004-S04 AC-05)', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    await openPageOfPayments(page);

    const origin = sdk(page).getByRole('region', { name: 'Where this client comes from' });
    await expect(origin.getByRole('term').filter({ hasText: 'Generated operations' })).toBeVisible();
    await sdk(page).getByRole('button', { name: 'Copy the command with --ops' }).click();

    await expect(sdk(page).getByRole('status')).toHaveText('Command copied');
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe('foundry client generate acme-payments --ops refunds.create --lang csharp');
  });

  for (const { theme, name } of THEMES) {
    for (const [title, language] of [['Python', 'python'], ['Java', 'java']] as const) {
      test(`Inès voit un bouton par langage et initialise le dépôt SDK ${title} d'acme-payments (AC-01) (${name})`, async ({ page }) => {
        await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
        const given = (written: string, stack: string) => ({ api: 'acme-payments', language: written, forge: 'github', repository: `payments-team/acme-payments-sdk-${stack}`,
          address: `https://github.com/payments-team/acme-payments-sdk-${stack}`, state: 'toInitialize', initializable: true });
        const [dotnet, other] = [given('csharp', 'dotnet'), given(language, language)];
        await page.route('**/api/portal/apis/acme-payments/sdk-repositories', route => route.fulfill({ json: { repositories: [dotnet, other] } }));
        await page.route(`**/api/portal/apis/acme-payments/sdk-repositories/${language}/**`, route => route.fulfill({
          json: { repositories: [dotnet, { ...other, state: 'initializing', initializable: false, pullRequest: `${other.address}/pull/1` }] }
        }));
        await openPageOfPayments(page);
        const repository = sdk(page).getByRole('region', { name: 'SDK repository' });
        await expect(repository.getByRole('button', { name: 'Initialise the .NET repository' })).toBeVisible();
        await repository.scrollIntoViewIfNeeded();
        await repository.screenshot({ path: `e2e-captures/sdk-repository-${language}-${name}.png` });

        await repository.getByRole('button', { name: `Initialise the ${title} repository` }).click();

        await expect(repository.getByRole('listitem').nth(1)).toHaveText(`${title} · initialising payments-team/acme-payments-sdk-${language} (new window)See the pull request (new window)`);
      });
    }

    test(`Lina de payments-team initialise le dépôt SDK .NET d'acme-payments : l'onglet lie la pull request ouverte (EP-007 AC-01, AC-03) (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openPageOfPayments(page);
      const repository = sdk(page).getByRole('region', { name: 'SDK repository' });
      await repository.scrollIntoViewIfNeeded();
      await repository.screenshot({ path: `e2e-captures/sdk-repository-to-initialise-${name}.png` });

      await repository.getByRole('button', { name: 'Initialise the .NET repository' }).click();

      await expect(repository.getByRole('listitem')).toHaveText('.NET · initialising payments-team/acme-payments-sdk-dotnet (new window)See the pull request (new window)');
      await expect(repository.getByRole('link', { name: 'See the pull request (new window)' })).toHaveAttribute('href', 'https://github.com/payments-team/acme-payments-sdk-dotnet/pull/1');
      await expect(repository.getByRole('button', { name: 'Initialise the .NET repository' })).toHaveCount(0);
      await repository.screenshot({ path: `e2e-captures/sdk-repository-initializing-${name}.png` });
    });
  }

  // EP-007-S06: whether the SDK is up to date, as Foundry answers it from the state of its repository.
  const pullRequest = 'https://github.com/payments-team/acme-payments-sdk-dotnet/pull/7';
  const FRESHNESS = [
    { title: 'Karim lit que le SDK .NET est à jour du contrat en vigueur (AC-01)', capture: 'up-to-date',
      row: { state: 'upToDate', contract: '2.4.0' }, text: 'up to date · contract 2.4.0' },
    { title: 'Karim lit que la régénération est en relecture, et son lien mène à la PR (AC-02)', capture: 'regeneration-in-review',
      row: { state: 'regenerationInReview', contract: '2.4.0', regeneration: '2.5.0', pullRequest }, text: 'contract 2.4.0 · regeneration 2.5.0 in review' },
    { title: 'Karim lit que la régénération est attendue quand aucune PR n\'est ouverte (AC-04)', capture: 'regeneration-expected',
      row: { state: 'regenerationExpected', contract: '2.4.0', regeneration: '2.5.0' }, text: 'contract 2.4.0 · regeneration 2.5.0 expected' },
  ];

  for (const { title, capture, row, text } of FRESHNESS) {
    for (const { theme, name } of THEMES) {
      test(`${title} (${name})`, async ({ page }) => {
        await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
        await page.route('**/api/portal/apis/acme-payments/sdk-repositories', route => route.fulfill({ json: { repositories: [{ api: 'acme-payments',
          language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet',
          address: 'https://github.com/payments-team/acme-payments-sdk-dotnet', initializable: false, ...row }] } }));
        await openPageOfPayments(page);
        const repository = sdk(page).getByRole('region', { name: 'SDK repository' });

        await expect(repository.getByText(`.NET · ${text}`, { exact: true })).toBeVisible();
        const link = repository.getByRole('link', { name: 'See the pull request (new window)' });
        if (row.pullRequest) {
          await expect(link).toHaveAttribute('href', pullRequest);
        } else {
          await expect(link).toHaveCount(0);
        }
        await expect(repository.getByRole('button')).toHaveCount(0);
        await repository.screenshot({ path: `e2e-captures/sdk-repository-${capture}-${name}.png` });
      });
    }
  }

  test('Karim de checkout-team voit le dépôt à initialiser, sans bouton pour l’initialiser (EP-007 AC-05)', async ({ page }) => {
    await page.route('**/api/portal/apis/acme-payments/sdk-repositories', route => route.fulfill({ json: { repositories: [{ api: 'acme-payments',
      language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'toInitialize',
      address: 'https://github.com/payments-team/acme-payments-sdk-dotnet', pullRequest: null, contract: null, initializable: false }] } }));
    await openPageOfPayments(page);
    const repository = sdk(page).getByRole('region', { name: 'SDK repository' });

    await expect(repository.getByRole('listitem')).toHaveText('.NET · to initialise payments-team/acme-payments-sdk-dotnet (new window)');
    await expect(repository.getByRole('link', { name: 'payments-team/acme-payments-sdk-dotnet (new window)' }))
      .toHaveAttribute('href', 'https://github.com/payments-team/acme-payments-sdk-dotnet');
    await expect(repository.getByRole('button')).toHaveCount(0);
  });

  for (const { theme, name } of THEMES) {
    test(`Quand le dépôt SDK est illisible, Karim voit encore son lien, dans un état inconnu, et le reste de la page (EP-007-S06 AC-03) (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.route('**/api/portal/apis/acme-payments/sdk-repositories', route => route.fulfill({ json: { repositories: [{ api: 'acme-payments',
        language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'unknown',
        address: 'https://github.com/payments-team/acme-payments-sdk-dotnet', pullRequest: null, contract: null, initializable: false }] } }));
      await openPageOfPayments(page);
      const repository = sdk(page).getByRole('region', { name: 'SDK repository' });

      await expect(repository.getByRole('listitem')).toHaveText('.NET · state unknown payments-team/acme-payments-sdk-dotnet (new window)');
      await expect(repository.getByRole('link', { name: 'payments-team/acme-payments-sdk-dotnet (new window)' }))
        .toHaveAttribute('href', 'https://github.com/payments-team/acme-payments-sdk-dotnet');
      await expect(repository.getByRole('button')).toHaveCount(0);
      await expect(sdk(page).getByRole('region', { name: 'Checked before release' })).toBeVisible();
      await repository.screenshot({ path: `e2e-captures/sdk-repository-unknown-${name}.png` });
    });
  }
});
