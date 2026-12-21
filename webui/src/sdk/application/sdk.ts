// The « SDK » panel of an API (FR-401, FR-410, FR-411, EP-004-S02) as pure functions: one card per language delivered,
// .NET only, « prêt » once its client is proven against the mock in Foundry's CI; the command that has Kiota generate the
// typed client in the person's repository, copied as it is; the packages of Kiota to add to the .NET project, the same for
// every API; a call of the generated client, aimed at the mock by default; where the client comes from and what is checked
// before release. No package of an API is published: the code is generated in the person's repository and reviewed there.
import type { ApiPage, CatalogueApi, ClientGenerator, ClientPackage, SdkRepository } from '../../shared/kernel/foundry';
import { auditText, countText, divergencesText } from '../../shared/kernel/apiFacts';
import { dayAndTime } from '../../shared/kernel/written';
import type { Label } from '../../shared/kernel/labels';
import type { SdkGateway } from './SdkGateway';

// What the panel reads: the generator and the page of the API, each on its own, so that one failing leaves the other.
export async function readClientGenerator(gateway: Pick<SdkGateway, 'clientGenerator'>): Promise<ClientGenerator> {
  return gateway.clientGenerator();
}

// The entry of the API in the catalogue the last pass kept: its dated audit, its divergences and its verified examples
// (EP-004-S03, FR-102); none when the catalogue does not hold it.
export async function readCatalogueEntry(gateway: Pick<SdkGateway, 'catalogue'>, name: string): Promise<CatalogueApi | null> {
  const catalogue = await gateway.catalogue({ scope: 'all', protocol: null });
  return catalogue.apis.find(api => api.name === name) ?? null;
}

export async function readApiPage(gateway: Pick<SdkGateway, 'apiPage'>, name: string): Promise<ApiPage> {
  return gateway.apiPage(name);
}

// The command of the command line that generates the client of the API in a language, as the person types it.
export function generateCommand(api: string, language: string): string {
  return `foundry client generate ${api} --lang ${language}`;
}

// The command that generates only the operations the person calls (EP-004-S04): each named by its operationId, Kiota
// keeping them alone and locking them in kiota-lock.json.
export function operationsCommand(api: string, language: string, operation: string): string {
  return `foundry client generate ${api} --ops ${operation} --lang ${language}`;
}

// The operation the command of the operations used shows as example (EP-004-S04 AC-05): one the API names by an operationId
// (Q3: the only names --ops takes), the one with the most reviewed examples, the first of the page on a tie or when the page
// gives no examples; none when no operation of the API has an operationId.
export function exampleOperation(page: ApiPage | null): string | null {
  const named = (page?.operations ?? []).filter(operation => operation.operation !== operation.key);
  const reviewed = (name: string) => page?.examples?.find(examples => examples.operation === name)?.examples.reviewed.length ?? 0;
  return named.reduce<string | null>((best, operation) =>
    best === null || reviewed(operation.operation) > reviewed(best) ? operation.operation : best, null);
}

// The name of the client of an API, as Foundry derives it for Kiota (EP-004-S02 Q5): each run of letters and digits starts
// with a capital, the rest is dropped, « Api » before a leading digit (« acme-payments » gives « AcmePayments »).
export function clientName(api: string): string {
  const words = (api.match(/[A-Za-z0-9]+/g) ?? []).map(word => word.charAt(0).toUpperCase() + word.slice(1)).join('');
  return /^\d/.test(words) ? `Api${words}` : words;
}

export type SdkCard = { language: string; title: string; state: string; line: string };

export type SdkLines = {
  cards: SdkCard[];
  // The language whose card is chosen: the first.
  chosen: string | null;
  snippetTitle: string;
  command: string;
  // The command of the operations used, an operation of the API as example, and what to replace in it; none when the API
  // names no operation by an operationId.
  operations: { command: string; hint: string } | null;
  packages: string[];
  // The call of the generated client, its comments in the person's language.
  snippet: string;
};

function languageTitle(label: Label, language: string): string {
  return label(`ui.sdk.language.${language}`);
}

function packageLine(found: ClientPackage): string {
  return `${found.name} ${found.version}`;
}

// The panel of the API of that name: its cards, the commands of the language chosen, the packages and the call of its client.
export function sdkLines(label: Label, api: string, mockUrl: string | null, generator: ClientGenerator, operation: string | null = null): SdkLines {
  const chosen = generator.languages[0] ?? null;
  const language = chosen?.language ?? 'csharp';
  const name = clientName(api);
  const folder = `src/Generated/${name}`;
  return {
    cards: generator.languages.map(language => ({
      language: language.language,
      title: languageTitle(label, language.language),
      state: label('ui.sdk.ready'),
      line: label('ui.sdk.card', generator.generator, generator.version),
    })),
    chosen: chosen?.language ?? null,
    snippetTitle: label('ui.sdk.snippet.title', api),
    command: generateCommand(api, language),
    operations: operation ? { command: operationsCommand(api, language, operation), hint: label('ui.sdk.ops.replace', operation) } : null,
    packages: (chosen?.packages ?? []).map(packageLine),
    snippet: [
      `// ${label('ui.sdk.snippet.generated', folder)}`,
      ...(mockUrl ? [`// ${label('ui.sdk.snippet.mock', mockUrl)}`] : []),
      'var adapter = new DefaultRequestAdapter(new AnonymousAuthenticationProvider());',
      `var client = new ${name}Client(adapter);`,
    ].join('\n'),
  };
}

export type OriginRow = { name: string; value: string };

// « D'où vient ce code » (EP-004-S02, EP-004-S03, FR-404): the contract and its version in force, the dated summary of its
// audit and its contract / traffic divergences as the catalogue keeps them, never their detail; the generator and its
// version pinned, with the date of its last successful proof, the reference contract and its verified examples, « ancienne »
// beyond the staleness threshold of the portal, or « pas encore éprouvé »; the operations generated, those the person uses
// (EP-004-S04); generated on demand in the repository, its version following the contract's.
export function originRows(label: Label, version: string | null, generator: ClientGenerator | null, entry: CatalogueApi | null = null): OriginRow[] {
  return [
    ...(version ? [{ name: label('ui.sdk.origin.contract'), value: label('ui.sdk.origin.contractValue', version) }] : []),
    ...(entry ? [
      { name: label('ui.sdk.origin.audit'), value: auditText(label, entry.audit) },
      { name: label('ui.sdk.origin.divergences'), value: divergencesText(label, entry.divergences) },
    ] : []),
    ...(generator ? [
      { name: label('ui.sdk.origin.generator'), value: `${generator.generator} ${generator.version}` },
      { name: label('ui.sdk.origin.proof'), value: proofText(label, generator) },
    ] : []),
    { name: label('ui.sdk.origin.operations'), value: label('ui.sdk.origin.operationsValue') },
    { name: label('ui.sdk.origin.generated'), value: label('ui.sdk.origin.generatedValue') },
    { name: label('ui.sdk.origin.version'), value: label('ui.sdk.origin.versionValue') },
  ];
}

function proofText(label: Label, generator: ClientGenerator): string {
  const proof = generator.proof;
  const day = dayAndTime(proof?.provedAt)?.[0];
  if (!proof || !day) {
    return label('ui.sdk.origin.notProved');
  }
  const proved = label('ui.sdk.origin.proved', day, proof.contract, proof.examples);
  return proof.stale ? label('ui.sdk.origin.proofStale', proved) : proved;
}

// « Vérifié » (EP-004-S03 AC-04, AC-05): how many verified examples of the API were replayed against the mock, reviewed by
// a person and their last test in Microcks passed; « 0 exemple vérifié » is shown and flagged « non vérifié », never hidden.
export type VerifiedLine = { text: string; unverified: string | null };

export function verifiedLine(label: Label, entry: CatalogueApi): VerifiedLine {
  const verified = entry.examples?.verified ?? 0;
  return { text: countText(label, 'ui.sdk.verified', verified), unverified: verified === 0 ? label('ui.sdk.unverified') : null };
}

export function checkedLines(label: Label): string[] {
  return [label('ui.sdk.checked.aot'), label('ui.sdk.checked.breaking'), label('ui.sdk.checked.review')];
}

// The SDK repositories of the API (EP-007), read on their own: a failure leaves the rest of the panel.
export async function readSdkRepositories(gateway: Pick<SdkGateway, 'apiSdkRepositories'>, name: string): Promise<SdkRepository[]> {
  return (await gateway.apiSdkRepositories(name)).repositories;
}

// The initialisation of an SDK repository by the owner team of the API (EP-007): its repositories as Foundry answers them,
// the link to the pull request included.
export async function initialiseSdkRepository(gateway: Pick<SdkGateway, 'initialiseSdkRepository'>, name: string, language: string): Promise<SdkRepository[]> {
  return (await gateway.initialiseSdkRepository(name, language)).repositories;
}

// A repository of the API: its language and state, the repository and the address of its page on its forge, whatever its
// state; the link to its pull request while it is initialised; its language when the person may initialise it now (owner
// team), null otherwise.
export type SdkRepositoryLine = { key: string; text: string; repository: string; address: string | null; pullRequest: string | null; initialise: string | null };

// Each SDK repository of the API as « .NET · à initialiser », « .NET · initialisation en cours », « .NET · autonome ·
// contrat 2.3.0 » or « .NET · état inconnu », with the repository it is.
export function sdkRepositoryLines(label: Label, repositories: SdkRepository[]): SdkRepositoryLine[] {
  return repositories.map(row => ({
    key: `${row.forge} ${row.repository}`,
    text: label('ui.sdk.repository.line', languageTitle(label, row.language), label(`ui.sdk.state.${row.state}`, ...(row.contract ? [row.contract] : []))),
    repository: row.repository,
    address: row.address ?? null,
    pullRequest: row.state === 'initializing' ? row.pullRequest ?? null : null,
    initialise: row.state === 'toInitialize' && row.initializable ? row.language : null,
  }));
}
