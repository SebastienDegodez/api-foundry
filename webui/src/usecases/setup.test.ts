// Ported from foundry-app/src/main/webui/src/lib/setup.test.js by scripts/migration/svelte2react.mjs
import { describe, expect, it } from 'vitest';
import { collectorConfig, contractsQuery, setupChoices, showsWithoutMicrocks, type SetupForm } from './setup';

describe('the first launch', () => {
  it('counts contracts only once a repository and a pattern are given', () => {
    expect(contractsQuery('', '**/openapi.yaml')).toBeNull();
    expect(contractsQuery('payments/order-api', '  ')).toBeNull();
    expect(contractsQuery(' payments/order-api ', ' **/openapi.{yaml,json}')).toEqual(
      { forge: 'github', repository: 'payments/order-api', files: '**/openapi.{yaml,json}' });
    expect(contractsQuery('contoso/Payments/order-api', '**/openapi.yaml', 'azure-devops')).toEqual(
      { forge: 'azure-devops', repository: 'contoso/Payments/order-api', files: '**/openapi.yaml' });
  });

  it('sends Microcks only when it was connected', () => {
    const chosen: SetupForm = { repository: 'payments/order-api ', contractFiles: ' **/openapi.yaml', delivery: 'zip',
      microcksUrl: ' https://microcks.preprod.local', serviceAccount: 'foundry-reader ' };
    expect(setupChoices({ ...chosen, microcks: 'connected' })).toEqual({ forge: 'github', repository: 'payments/order-api',
      contractFiles: '**/openapi.yaml', delivery: 'zip',
      microcks: { url: 'https://microcks.preprod.local', serviceAccount: 'foundry-reader' } });
    expect(setupChoices({ ...chosen, microcks: 'skipped' }).microcks).toBeNull();
    expect(setupChoices({ ...chosen, microcks: 'undecided' }).microcks).toBeNull();
    expect(setupChoices({ ...chosen, forge: 'azure-devops' }).forge).toBe('azure-devops');
  });

  it('points the Collector at the OTLP/HTTP port of the host', () => {
    expect(collectorConfig({ protocol: 'https:', hostname: 'foundry.preprod.local' }, 'issued later')).toBe(
      'endpoint: https://foundry.preprod.local:4318\nheaders:\n  x-foundry-token: <issued later>');
  });

  it('shows the banner without Microcks outside the first launch only', () => {
    expect(showsWithoutMicrocks({ withoutMicrocks: true }, 'generate')).toBe(true);
    expect(showsWithoutMicrocks({ withoutMicrocks: true }, 'onboarding')).toBe(false);
    expect(showsWithoutMicrocks({ withoutMicrocks: false }, 'generate')).toBe(false);
    expect(showsWithoutMicrocks(null, 'generate')).toBe(false);
  });
});
