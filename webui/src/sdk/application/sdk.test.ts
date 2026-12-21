import { describe, expect, it, vi } from 'vitest';
import type { ApiPage, ClientGenerator } from '../../shared/kernel/foundry';
import type { CatalogueApi } from '../../shared/kernel/foundry';
import { checkedLines, clientName, exampleOperation, generateCommand, initialiseSdkRepository, operationsCommand, originRows, readApiPage, readCatalogueEntry, readClientGenerator, readSdkRepositories, sdkLines, sdkRepositoryLines, verifiedLine } from './sdk';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');

const kiota: ClientGenerator = {
  generator: 'Kiota',
  version: '1.40.0',
  languages: [{ language: 'csharp', packages: [{ name: 'Microsoft.Kiota.Abstractions', version: '2.2.0' }, { name: 'Microsoft.Kiota.Bundle', version: '2.2.0' }] }],
};

describe('the SDK panel of an API', () => {
  it('gives the command that generates the client, as the person types it', () => {
    expect(generateCommand('acme-payments', 'csharp')).toBe('foundry client generate acme-payments --lang csharp');
  });

  it('gives the command that generates only the operations the person calls (EP-004-S04 AC-05)', () => {
    expect(operationsCommand('acme-payments', 'csharp', 'refunds.create')).toBe('foundry client generate acme-payments --ops refunds.create --lang csharp');
  });

  it('takes as example the operation with an operationId that has the most reviewed examples, the first in the page on a tie (EP-004-S04 AC-05, Q3)', () => {
    const reviewed = (count: number) => ({ reviewed: Array.from({ length: count }, (_, index) => ({ example: `e${index}` })), automatic: [], allVerified: true });
    const page = {
      operations: [
        { operation: 'GET /health', key: 'GET /health', group: null },
        { operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', group: 'paiements' },
        { operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements' },
      ],
      examples: [
        { operation: 'GET /health', key: 'GET /health', group: null, examples: reviewed(5) },
        { operation: 'payments.capture', key: 'POST /payments/{paymentId}/capture', group: 'paiements', examples: reviewed(1) },
        { operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', examples: reviewed(2) },
      ],
    } as unknown as ApiPage;
    expect(exampleOperation(page)).toBe('refunds.create');
    expect(exampleOperation({ ...page, examples: undefined })).toBe('payments.capture');
    expect(exampleOperation({ ...page, operations: [page.operations[0]!] })).toBeNull();
    expect(exampleOperation(null)).toBeNull();
  });

  it('adds the command of the operations used beside the one of the whole client, with what to replace (EP-004-S04 AC-05)', () => {
    const lines = sdkLines(label, 'acme-payments', null, kiota, 'refunds.create');
    expect(lines.command).toBe('foundry client generate acme-payments --lang csharp');
    expect(lines.operations).toEqual({ command: 'foundry client generate acme-payments --ops refunds.create --lang csharp', hint: 'ui.sdk.ops.replace|refunds.create' });
    expect(sdkLines(label, 'acme-payments', null, kiota, null).operations).toBeNull();
  });

  it.each([
    ['acme-payments', 'AcmePayments'],
    ['Order API', 'OrderAPI'],
    ['3d-secure', 'Api3dSecure'],
  ])('names the client of %s as Foundry derives it for Kiota', (api, name) => {
    expect(clientName(api)).toBe(name);
  });

  it('shows the .NET card ready, the command, the packages in Kiota\'s order and the call of the client aimed at the mock', () => {
    const lines = sdkLines(label, 'acme-payments', 'https://microcks.acme.test/rest/acme-payments/2.3.0', kiota);

    expect(lines.cards).toEqual([{ language: 'csharp', title: 'ui.sdk.language.csharp', state: 'ui.sdk.ready', line: 'ui.sdk.card|Kiota|1.40.0' }]);
    expect(lines.chosen).toBe('csharp');
    expect(lines.snippetTitle).toBe('ui.sdk.snippet.title|acme-payments');
    expect(lines.command).toBe('foundry client generate acme-payments --lang csharp');
    expect(lines.packages).toEqual(['Microsoft.Kiota.Abstractions 2.2.0', 'Microsoft.Kiota.Bundle 2.2.0']);
    expect(lines.snippet).toBe([
      '// ui.sdk.snippet.generated|src/Generated/AcmePayments',
      '// ui.sdk.snippet.mock|https://microcks.acme.test/rest/acme-payments/2.3.0',
      'var adapter = new DefaultRequestAdapter(new AnonymousAuthenticationProvider());',
      'var client = new AcmePaymentsClient(adapter);',
    ].join('\n'));
  });

  it('leaves the mock out of the call when Foundry knows none, and offers no card without a language', () => {
    expect(sdkLines(label, 'acme-payments', null, kiota).snippet).not.toContain('ui.sdk.snippet.mock');
    const none = sdkLines(label, 'acme-payments', null, { ...kiota, languages: [] });
    expect([none.cards, none.chosen, none.packages, none.command]).toEqual([[], null, [], 'foundry client generate acme-payments --lang csharp']);
  });

  it('says where the client comes from, the contract and the generator once read', () => {
    expect(originRows(label, '2.3.0', kiota)).toEqual([
      { name: 'ui.sdk.origin.contract', value: 'ui.sdk.origin.contractValue|2.3.0' },
      { name: 'ui.sdk.origin.generator', value: 'Kiota 1.40.0' },
      { name: 'ui.sdk.origin.proof', value: 'ui.sdk.origin.notProved' },
      { name: 'ui.sdk.origin.operations', value: 'ui.sdk.origin.operationsValue' },
      { name: 'ui.sdk.origin.generated', value: 'ui.sdk.origin.generatedValue' },
      { name: 'ui.sdk.origin.version', value: 'ui.sdk.origin.versionValue' },
    ]);
    expect(originRows(label, null, null).map(row => row.name)).toEqual(['ui.sdk.origin.operations', 'ui.sdk.origin.generated', 'ui.sdk.origin.version']);
    expect(checkedLines(label)).toEqual(['ui.sdk.checked.aot', 'ui.sdk.checked.breaking', 'ui.sdk.checked.review']);
  });

  const payments: CatalogueApi = {
    name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] },
    audit: { errors: 0, warnings: 3, auditedAt: '2026-12-07T10:20:00', failedAt: null },
    divergences: { breaking: 0, nonBreaking: 0, accepted: 0, checkedAt: '2026-12-08T08:00:00', ageMinutes: 120 },
    examples: { reviewed: 9, deliveredAt: '2026-12-08T09:00:00', verified: 7, verifiedAt: '2026-12-08T09:30:00' },
  };

  it('says on which reference contract and how many examples the pinned Kiota was proved, and when (EP-004-S03 AC-01, AC-03)', () => {
    const proved = { ...kiota, proof: { provedAt: '2026-12-08T06:00:00', contract: 'order-api-1.3', examples: 12, stale: false } };

    expect(originRows(label, '2.3.0', proved, payments).slice(0, 5)).toEqual([
      { name: 'ui.sdk.origin.contract', value: 'ui.sdk.origin.contractValue|2.3.0' },
      { name: 'ui.sdk.origin.audit', value: 'ui.catalogue.audit.summary|ui.catalogue.audit.errors.zero|0|ui.catalogue.audit.warnings.many|3|2026-12-07|10:20' },
      { name: 'ui.sdk.origin.divergences', value: 'ui.catalogue.divergences.checked|ui.catalogue.divergences.none|ui.catalogue.verified|ui.catalogue.age.hours|2' },
      { name: 'ui.sdk.origin.generator', value: 'Kiota 1.40.0' },
      { name: 'ui.sdk.origin.proof', value: 'ui.sdk.origin.proved|2026-12-08|order-api-1.3|12' },
    ]);
    expect(originRows(label, null, { ...proved, proof: { ...proved.proof, stale: true } })[1]?.value)
      .toBe('ui.sdk.origin.proofStale|ui.sdk.origin.proved|2026-12-08|order-api-1.3|12');
  });

  it('counts the verified examples replayed against the mock, and flags an API without any as not verified (AC-04, AC-05)', () => {
    expect(verifiedLine(label, payments)).toEqual({ text: 'ui.sdk.verified.many|7', unverified: null });
    expect(verifiedLine(label, { ...payments, examples: null })).toEqual({ text: 'ui.sdk.verified.zero|0', unverified: 'ui.sdk.unverified' });
  });

  it('reads the entry of the API in the whole catalogue, none when the catalogue does not hold it', async () => {
    const catalogue = vi.fn(async () => ({ apis: [payments], verifiedAt: null, ageMinutes: null, stale: false, protocols: [], recentChanges: [] }));
    await expect(readCatalogueEntry({ catalogue }, 'acme-payments')).resolves.toBe(payments);
    await expect(readCatalogueEntry({ catalogue }, 'shipping-api')).resolves.toBeNull();
    expect(catalogue).toHaveBeenCalledWith({ scope: 'all', protocol: null });
  });

  it('reads the generator and the page of the API through its gateway', async () => {
    const page = { name: 'acme-payments' } as never;
    await expect(readClientGenerator({ clientGenerator: async () => kiota })).resolves.toBe(kiota);
    await expect(readApiPage({ apiPage: async name => (name === 'acme-payments' ? page : Promise.reject(new Error(name))) }, 'acme-payments')).resolves.toBe(page);
  });

  it('writes each SDK repository of the API as its language and its state, with the repository (EP-007 AC-01)', async () => {
    const given = { api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'toInitialize' };
    await expect(readSdkRepositories({ apiSdkRepositories: async name => ({ repositories: name === 'acme-payments' ? [given] : [] }) }, 'acme-payments')).resolves.toEqual([given]);
    expect(sdkRepositoryLines(label, [given])).toEqual([{ key: 'github payments-team/acme-payments-sdk-dotnet',
      text: 'ui.sdk.repository.line|ui.sdk.language.csharp|ui.sdk.state.toInitialize', repository: 'payments-team/acme-payments-sdk-dotnet',
      address: null, pullRequest: null, initialise: null }]);
  });

  it('offers the initialisation of a repository to initialise only when the person may initialise it (EP-007 AC-05)', () => {
    const repository = { api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'toInitialize' };
    expect(sdkRepositoryLines(label, [{ ...repository, initializable: true }]).map(line => line.initialise)).toEqual(['csharp']);
    expect(sdkRepositoryLines(label, [{ ...repository, initializable: false }]).map(line => line.initialise)).toEqual([null]);
    expect(sdkRepositoryLines(label, [{ ...repository, state: 'initializing', initializable: true }]).map(line => line.initialise)).toEqual([null]);
  });

  it('links the pull request while the repository is initialised, then names the contract it is autonomous on (EP-007 AC-01, AC-04)', () => {
    const repository = { api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet' };
    const pullRequest = 'https://github.com/payments-team/acme-payments-sdk-dotnet/pull/1';
    expect(sdkRepositoryLines(label, [{ ...repository, state: 'initializing', pullRequest }])).toEqual([expect.objectContaining({
      text: 'ui.sdk.repository.line|ui.sdk.language.csharp|ui.sdk.state.initializing', pullRequest, initialise: null })]);
    expect(sdkRepositoryLines(label, [{ ...repository, state: 'autonomous', pullRequest, contract: '2.3.0' }])).toEqual([expect.objectContaining({
      text: 'ui.sdk.repository.line|ui.sdk.language.csharp|ui.sdk.state.autonomous|2.3.0', pullRequest: null })]);
  });

  it('keeps the address of the repository on its forge whatever its state, unknown included (EP-007 AC-05)', () => {
    const address = 'https://github.com/payments-team/acme-payments-sdk-dotnet';
    expect(sdkRepositoryLines(label, [{ api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet',
      state: 'unknown', address, initializable: true }])).toEqual([expect.objectContaining({
      text: 'ui.sdk.repository.line|ui.sdk.language.csharp|ui.sdk.state.unknown', address, pullRequest: null, initialise: null })]);
  });

  it('initialises the repository of the API in the language, answered with its repositories (EP-007 AC-01)', async () => {
    const opened = { api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'initializing' };
    const initialise = vi.fn(async () => ({ repositories: [opened] }));
    await expect(initialiseSdkRepository({ initialiseSdkRepository: initialise }, 'acme-payments', 'csharp')).resolves.toEqual([opened]);
    expect(initialise).toHaveBeenCalledWith('acme-payments', 'csharp');
  });
});
