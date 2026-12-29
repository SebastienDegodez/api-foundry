import type { AiProvider, AiProviders, BuiltFile, Catalogue, ClientGenerator, DeclaredSandbox, PartnerCompany, PartnerCompanyDecision, PartnerCompanyImported, SdkRepository } from '../../shared/kernel/foundry';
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

// The languages an administrator gives an SDK repository for (EP-007), as Kiota names them, each with the forges Foundry initialises
// one on in that language and the way each forge names a repository.
export const SDK_LANGUAGES: Record<string, Record<string, string>> = {
  csharp: { github: 'payments-team/acme-payments-sdk-dotnet', 'azure-devops': 'contoso/Payments/acme-payments-sdk-dotnet' },
  java: { github: 'payments-team/acme-payments-sdk-java' },
  python: { github: 'payments-team/acme-payments-sdk-python' }
};

// Those the instance offers, and those this API already has a repository in, given again once its pipeline was revoked; every one while
// the instance has not said, as Foundry refuses the others itself.
export function sdkLanguages(generator: ClientGenerator | null, given: SdkRepository[], api: string): string[] {
  const languages = Object.keys(SDK_LANGUAGES);
  const kept = new Set([...generator?.languages ?? [], ...given.filter(repository => repository.api === api)].map(row => row.language));
  return generator ? languages.filter(language => kept.has(language)) : languages;
}

// The one chosen while it is among those offered, else the first of them.
export function chosenAmong(offered: string[], chosen: string): string {
  return offered.includes(chosen) ? chosen : offered[0] ?? '';
}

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

export type PartnerCompanyRow = {
  key: string;
  name: string;
  portal: string;
  issuer: string;
  administrator: string;
  declaration: string;
  // « modifiée par Nadia le 2027-02-03 », none for a company as it was declared.
  change: string | null;
  // Whether it is changed and withdrawn here: never a company the settings seed.
  decidable: boolean;
};

const dayOf = (at: string | null) => dayAndTime(at)?.[0] ?? at;

// Each partner company (FR-603): the address of its portal, which its people open, its issuer, its administrator,
// « déclarée par Nadia le 2027-01-06 », or that the settings of the platform seed it, and who changed it last.
export function partnerCompanyRows(label: Label, companies: PartnerCompany[]): PartnerCompanyRow[] {
  return companies.map(row => ({
    key: row.company,
    name: row.name,
    portal: `/#portal/${row.address}`,
    issuer: row.issuer,
    administrator: row.administrator ?? '—',
    declaration: row.declaredBy
      ? label('ui.admin.partners.declared', row.declaredBy, dayOf(row.declaredAt))
      : label('ui.admin.partners.seeded'),
    change: row.changedBy ? label('ui.admin.partners.changed', row.changedBy, dayOf(row.changedAt)) : null,
    decidable: row.revision !== null
  }));
}

// The sandbox repository as the Administration shows it (FR-604): « acme-org/sandbox · déclaré par Thomas le 2026-12-09 », how its
// workflow stands, and the pull requests to open: the one a person merges, then those Foundry does, unless they wait for a person.
export type SandboxLine = { text: string; workflow: string; inPlace: boolean; links: { href: string; text: string }[] };

export function sandboxLine(label: Label, declared: DeclaredSandbox): SandboxLine {
  const awaited = declared.workflow === 'toMerge' && declared.workflowPullRequest === null;
  return {
    text: label('ui.admin.sandbox.declared', declared.name, declared.by, dayOf(declared.at)),
    workflow: label(`ui.admin.sandbox.workflow.${awaited ? 'none' : declared.workflow}`),
    inPlace: declared.workflow === 'inPlace',
    links: [
      ...(declared.workflowPullRequest === null ? [] : [{ href: declared.workflowPullRequest, text: label('ui.admin.sandbox.workflow.link') }]),
      ...declared.mocksPullRequests.map(({ address, number, pending }) => ({ href: address, text: label(`ui.admin.sandbox.mocks.${pending ? 'pending' : 'link'}`, number) }))
    ]
  };
}

export type PartnerCompanyJournalLine = { key: number; text: string };

// The journal of the partner companies, a line per decision: « Nadia · 2027-02-10 · Lumen Bank · retrait ». A change of the name
// or of the address alone says by itself which company it is about: « Nadia · 2027-02-08 · nom : Lumen Bank → Lumen Group ».
export function partnerCompanyJournal(label: Label, decisions: PartnerCompanyDecision[]): PartnerCompanyJournalLine[] {
  return decisions.map(({ by, at, company, kind, changes }, index) => {
    const named = kind === 'change' && changes.every(({ subject }) => subject === 'name' || subject === 'address');
    const decided = kind === 'change'
      ? changes.map(({ subject, from, to }) => label('ui.admin.partners.journal.change', label(`ui.admin.partners.journal.${subject}`), from ?? '—', to ?? '—'))
      : [label(`ui.admin.partners.journal.${kind}`)];
    // Counted from the oldest: a decision keeps its key when another one is made.
    return { key: decisions.length - index, text: label('ui.admin.partners.journal.line', by, dayOf(at), [...(named ? [] : [company]), ...decided].join(' · ')) };
  });
}

// What is said once the file of a company is saved, with how many APIs open to it the file only counts.
export function partnerCompanyExported(label: Label, name: string, file: BuiltFile): string {
  const { unnamedOpenings } = JSON.parse(file.text) as { unnamedOpenings: number };
  return [label('ui.admin.partners.export.done', name, file.name), ...countedLines(label, 'ui.admin.partners.export.unnamed', unnamedOpenings)].join(' ');
}

const countedLines = (label: Label, key: string, count: number): string[] => (count > 0 ? [label(`${key}.${count === 1 ? 'one' : 'many'}`, count)] : []);

export type PartnerCompanyImportResult = { title: string; lines: string[] };

// « Lumen Bank est importée », then what became of each API its file names and how many it only counts: « acme-payments : à confirmer
// par son équipe »; or that it is imported and the rest cannot be read.
export function partnerCompanyImportResult(label: Label, { imported }: PartnerCompanyImported): PartnerCompanyImportResult {
  if (!imported) {
    return { title: label('ui.admin.partners.import.unread.title'), lines: [label('ui.admin.partners.import.unread')] };
  }
  const lines = [
    ...(['awaiting', 'decided', 'withoutOwner', 'notFound'] as const).flatMap(became => imported[became].map(api => label(`ui.admin.partners.import.${became}`, api))),
    ...countedLines(label, 'ui.admin.partners.import.unnamed', imported.unnamed)
  ];
  return { title: label('ui.admin.partners.import.done', imported.name), lines: lines.length > 0 ? lines : [label('ui.admin.partners.import.none')] };
}

// What a company loses when it is withdrawn, as Foundry counted it: « Lumen Bank perd l'accès à 1 API »; or that it could not be
// counted, which keeps no one from withdrawing it.
export function lossOf(label: Label, { name, openApis }: PartnerCompany): string {
  const counted = openApis === 1 ? 'one' : 'many';
  const lost = openApis === 0 ? 'none' : counted;
  return label(`ui.admin.partners.withdraw.loss.${openApis === null ? 'unknown' : lost}`, name, openApis);
}

// The field of a partner company each refusal is about; none for one about the whole company (« a changé depuis que vous l'avez lue »).
const REFUSED_FIELDS: Record<string, 'name' | 'address' | 'issuer' | 'administrator'> = {
  PartnerCompanyAlreadyDeclared: 'name',
  PartnerCompanyNameUnreadable: 'name',
  PartnerPortalAddressTaken: 'address',
  PartnerPortalAddressUnreadable: 'address',
  PartnerIssuerTaken: 'issuer',
  PartnerIssuerReserved: 'issuer',
  PartnerIssuerUnreadable: 'issuer',
  PartnerAdministratorUnreadable: 'administrator'
};

export const refusedField = (reason: string | undefined) => REFUSED_FIELDS[reason ?? ''];
