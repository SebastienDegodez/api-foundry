import { describe, expect, it } from 'vitest';
import { callTime, credentialText, enabledFor, providerRows, refusedField, sandboxLine, chosenAmong, sdkApis, sdkLanguages, sdkRows } from './admin';
import { labelOf } from '../../shared/kernel/labels';

const labels = {
  'ui.admin.providers.allSpaces': 'All spaces',
  'ui.admin.providers.noSpace': 'No space',
  'ui.admin.providers.tokenFrom': 'Token from environment {0}',
  'ui.admin.providers.keyFrom': 'Key from file {0}',
  'ui.admin.providers.noKey': 'No key'
};
const label = (key: any, ...parameters: any[]) => labelOf(labels, key, ...parameters);
const copilot = { provider: 'copilot-cli', model: 'gpt-4.1', endpoint: '/usr/bin/copilot',
  credential: 'COPILOT_GITHUB_TOKEN', everySpace: true, spaces: [] };
const openAi = { provider: 'openai', model: 'gpt-4o-mini', endpoint: 'https://api.openai.com/v1',
  credential: '/var/run/secrets/openai/key', everySpace: false, spaces: ['payments-team'] };

describe('the Administration screen of the AI providers', () => {
  it('lists the known providers first, each one not enabled as not configured', () => {
    expect(providerRows({ providers: [openAi] })).toEqual([
      { provider: 'copilot-cli', configured: false }, { configured: true, ...openAi }]);
    expect(providerRows({ providers: [openAi, copilot, { ...openAi, provider: 'local' }] }).map((row: any) => row.provider))
      .toEqual(['copilot-cli', 'openai', 'local']);
    expect(providerRows({}).map((row: any) => row.configured)).toEqual([false, false]);
  });

  it('says which spaces a provider serves', () => {
    expect(enabledFor(label, { configured: true, ...copilot })).toBe('All spaces');
    expect(enabledFor(label, { configured: true, ...openAi })).toBe('payments-team');
    expect(enabledFor(label, { configured: true, ...openAi, spaces: ['a-team', 'b-team'] })).toBe('a-team, b-team');
    expect(enabledFor(label, { configured: true, ...openAi, spaces: [] })).toBe('No space');
    expect(enabledFor(label, { provider: 'openai', configured: false })).toBe('—');
  });

  it('says where a secret comes from, never the secret', () => {
    expect(credentialText(label, copilot)).toBe('Token from environment COPILOT_GITHUB_TOKEN');
    expect(credentialText(label, openAi)).toBe('Key from file /var/run/secrets/openai/key');
    expect(credentialText(label, { ...openAi, credential: '' })).toBe('No key');
  });

  it('writes when a call was kept in the person\'s language', () => {
    expect(callTime('2026-12-04T09:00:00Z', 'en')).toMatch(/2026|26/);
    expect(callTime('not a time', 'en')).toBe('not a time');
  });
});

describe('the SDK repositories of the Administration (EP-007)', () => {
  const sdkLabel = (key: any, ...parameters: any[]) =>
    labelOf({ 'ui.sdk.language.csharp': '.NET', 'ui.sdk.state.toInitialize': 'to initialise' }, key, ...parameters);

  it('writes each repository given with its language and its state as the person reads them', () => {
    expect(sdkRows(sdkLabel, [{ api: 'acme-payments', language: 'csharp', forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'toInitialize' }]))
      .toEqual([{ key: 'github payments-team/acme-payments-sdk-dotnet', api: 'acme-payments', language: '.NET', repository: 'payments-team/acme-payments-sdk-dotnet', state: 'to initialise' }]);
  });

  it('offers each API of the catalogue once, by name', () => {
    const api = (name: string) => ({ name } as never);
    expect(sdkApis({ apis: [api('acme-payments'), api('acme-orders'), api('acme-payments')] } as never)).toEqual(['acme-orders', 'acme-payments']);
  });

  it('gives a repository in the languages it knows that the instance offers, in every one while it has not said (AC-05)', () => {
    const offering = (...languages: string[]) => ({ generator: 'Kiota', version: '1.40.0', languages: languages.map(language => ({ language })) }) as never;
    expect(sdkLanguages(null, [], 'acme-payments')).toEqual(['csharp', 'java', 'python']);
    expect(sdkLanguages(offering('python', 'go', 'csharp'), [], 'acme-payments')).toEqual(['csharp', 'python']);
    expect(sdkLanguages(offering('csharp'), [], 'acme-payments')).toEqual(['csharp']);
    expect(sdkLanguages(offering('go'), [], 'acme-payments')).toEqual([]);
    const given = [{ api: 'acme-payments', language: 'csharp' }] as never;
    expect([sdkLanguages(offering('python'), given, 'acme-payments'), sdkLanguages(offering('python'), given, 'acme-orders')]).toEqual([['csharp', 'python'], ['python']]);
    expect([chosenAmong(['a', 'b'], 'b'), chosenAmong(['a', 'b'], 'c'), chosenAmong([], 'c')]).toEqual(['b', 'a', '']);
  });
});

describe('the sandbox repository (FR-604)', () => {
  const keyed = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
  const declared = { forge: 'github', name: 'acme-org/sandbox', by: 'Thomas', at: '2026-12-09T12:00:00Z', workflow: 'inPlace' as const, workflowPullRequest: null, mocksPullRequests: [] };

  it('says who declared it and how its workflow stands', () => {
    expect(sandboxLine(keyed, declared)).toEqual({
      text: 'ui.admin.sandbox.declared acme-org/sandbox Thomas 2026-12-09', workflow: 'ui.admin.sandbox.workflow.inPlace', inPlace: true, links: []
    });
  });

  it('gives the pull requests open there, and says when the one of the workflow is still to come', () => {
    expect(sandboxLine(keyed, { ...declared, workflow: 'toMerge' }).workflow).toBe('ui.admin.sandbox.workflow.none');
    expect(sandboxLine(keyed, { ...declared, workflow: 'toMerge', workflowPullRequest: 'https://github.com/1', mocksPullRequests: [{ number: 2, address: 'https://github.com/2', pending: false }, { number: 3, address: 'https://github.com/3', pending: true }] })).toMatchObject({
      workflow: 'ui.admin.sandbox.workflow.toMerge', inPlace: false,
      links: [{ href: 'https://github.com/1', text: 'ui.admin.sandbox.workflow.link' }, { href: 'https://github.com/2', text: 'ui.admin.sandbox.mocks.link 2' }, { href: 'https://github.com/3', text: 'ui.admin.sandbox.mocks.pending 3' }]
    });
    expect(sandboxLine(keyed, { ...declared, workflow: 'unread' }).workflow).toBe('ui.admin.sandbox.workflow.unread');
  });
});

describe('the refusals of a partner company (FR-603)', () => {
  it.each([
    ['PartnerCompanyAlreadyDeclared', 'name'], ['PartnerCompanyNameUnreadable', 'name'], ['PartnerPortalAddressTaken', 'address'], ['PartnerPortalAddressUnreadable', 'address'],
    ['PartnerIssuerTaken', 'issuer'], ['PartnerIssuerReserved', 'issuer'], ['PartnerIssuerUnreadable', 'issuer'], ['PartnerAdministratorUnreadable', 'administrator'],
    ['PartnerCompanyChanged', undefined], [undefined, undefined]
  ])('%s is about the field %s', (reason, field) => {
    expect(refusedField(reason)).toBe(field);
  });
});
