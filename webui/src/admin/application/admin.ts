import type { AiProvider, AiProviders, Catalogue, PartnerCompany, SdkRepository } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { dayAndTime } from '../../shared/kernel/written';
// The Administration screen of the AI providers (PRD §19, Administration :
// fournisseurs IA; E4.5, §11 Audit) as pure functions: what the administrator
// reads of the providers Foundry's settings enable and of their calls. Every
// rule (who may read, which spaces a provider serves, what a call keeps) is
// Foundry's: the screen only shows its answers.

// The providers Foundry knows, in the order of zone 2: each enabled one with
// its settings, each other one « Not configured ».
const KNOWN = ['copilot-cli', 'openai'];

// An enabled provider as Foundry answered it, or one it knows and the instance does not enable.
export type ProviderRow = ({ configured: true } & AiProvider) | { configured: false; provider: string };

export function providerRows(providers: Partial<AiProviders>): ProviderRow[] {
  const enabled = providers.providers ?? [];
  const known = KNOWN.map(provider => enabled.find(row => row.provider === provider) ?? { provider, configured: false });
  const others = enabled.filter(row => !KNOWN.includes(row.provider));
  return [...known, ...others].map(row => ({ configured: true, ...row }) as ProviderRow);
}

// « All spaces », or the spaces named, or « No space » when it names none.
export function enabledFor(label: Label, row: ProviderRow): string {
  if (!row.configured) {
    return '—';
  }
  if (row.everySpace) {
    return label('ui.admin.providers.allSpaces');
  }
  return row.spaces.length ? row.spaces.join(', ') : label('ui.admin.providers.noSpace');
}

// Where the secret comes from, never the secret: an environment variable for
// Copilot CLI, a key file for an endpoint, or no key.
export function credentialText(label: Label, row: Pick<AiProvider, 'provider' | 'credential'>): string {
  if (row.provider === 'copilot-cli') {
    return label('ui.admin.providers.tokenFrom', row.credential);
  }
  return row.credential ? label('ui.admin.providers.keyFrom', row.credential) : label('ui.admin.providers.noKey');
}

// When a call was kept, as the person's language writes a date and time.
export function callTime(at: string, language: string): string {
  const time = new Date(at);
  return Number.isNaN(time.getTime()) ? at : time.toLocaleString(language, { dateStyle: 'short', timeStyle: 'short' });
}

// The SDK repositories (EP-007): the language an administrator gives a repository for, .NET only, as Kiota names it.
export const SDK_LANGUAGE = 'csharp';

export type SdkRow = { key: string; api: string; language: string; repository: string; state: string };

// Each repository given, its language and state as the person reads them (« .NET », « à initialiser »).
export function sdkRows(label: Label, repositories: SdkRepository[]): SdkRow[] {
  return repositories.map(row => ({
    key: `${row.forge} ${row.repository}`,
    api: row.api,
    language: label(`ui.sdk.language.${row.language}`),
    repository: row.repository,
    state: label(`ui.sdk.state.${row.state}`)
  }));
}

// The APIs of the catalogue an administrator may give an SDK repository for, by name.
export function sdkApis(catalogue: Catalogue): string[] {
  return [...new Set(catalogue.apis.map(api => api.name))].sort((left, right) => left.localeCompare(right));
}

export type PartnerCompanyRow = { key: string; name: string; portal: string; issuer: string; administrator: string; declaration: string };

// Each partner company (FR-603): the address of its portal, which its people open, its issuer, its administrator, and
// « déclarée par Nadia le 2027-01-06 », or that the settings of the platform seed it.
export function partnerCompanyRows(label: Label, companies: PartnerCompany[]): PartnerCompanyRow[] {
  return companies.map(row => ({
    key: row.company,
    name: row.name,
    portal: `/#portal/${row.company}`,
    issuer: row.issuer,
    administrator: row.administrator ?? '—',
    declaration: row.declaredBy
      ? label('ui.admin.partners.declared', row.declaredBy, dayAndTime(row.declaredAt)?.[0] ?? row.declaredAt)
      : label('ui.admin.partners.seeded')
  }));
}
