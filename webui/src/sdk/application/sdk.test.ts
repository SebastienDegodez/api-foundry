import { describe, expect, it } from 'vitest';
import type { ClientGenerator } from '../../shared/kernel/foundry';
import { checkedLines, clientName, generateCommand, originRows, readApiPage, readClientGenerator, sdkLines } from './sdk';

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
      { name: 'ui.sdk.origin.generated', value: 'ui.sdk.origin.generatedValue' },
      { name: 'ui.sdk.origin.version', value: 'ui.sdk.origin.versionValue' },
    ]);
    expect(originRows(label, null, null).map(row => row.name)).toEqual(['ui.sdk.origin.generated', 'ui.sdk.origin.version']);
    expect(checkedLines(label)).toEqual(['ui.sdk.checked.aot', 'ui.sdk.checked.breaking', 'ui.sdk.checked.review']);
  });

  it('reads the generator and the page of the API through its gateway', async () => {
    const page = { name: 'acme-payments' } as never;
    await expect(readClientGenerator({ clientGenerator: async () => kiota })).resolves.toBe(kiota);
    await expect(readApiPage({ apiPage: async name => (name === 'acme-payments' ? page : Promise.reject(new Error(name))) }, 'acme-payments')).resolves.toBe(page);
  });
});
