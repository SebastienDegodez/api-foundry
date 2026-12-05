// Ported from foundry-app/src/main/webui/src/lib/admin.js by scripts/migration/svelte2react.mjs
import type { AiProvider, AiProviders } from '../ports/FoundryApi';
import type { Label } from './labels';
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
