// The « SDK » panel of an API (FR-401, FR-410, FR-411, EP-004-S02) as pure functions: one card per language delivered,
// « prêt » once its client is proven against the mock in Foundry's CI, « non éprouvé » and without any command before
// (EP-004-S20, EP-004-S22); for the language chosen, the command that has Kiota generate the typed client in the person's
// repository, as Foundry answers it, copied as it is; the packages of Kiota to add to the project, the same for every API;
// in .NET, a call of the generated client, aimed at the mock by default; where the client comes from and what is checked
// before release. No package of an API is published: the code is generated in the person's repository and reviewed there.
import type { ApiPage, CatalogueApi, ClientCommands, ClientGenerator, ClientLanguage, ClientPackage, GeneratorProof, SdkRepository } from '../../shared/kernel/foundry';
import { auditText, countText, divergencesText } from '../../shared/kernel/apiFacts';
import { dayAndTime } from '../../shared/kernel/written';
import type { Label } from '../../shared/kernel/labels';
import { DOTNET, shellWord } from '../../shared/kernel/shell';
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

// The command Foundry answers, with the words of the person in it as a shell reads them, so that the command copied is the
// command typed: the name of the API and, for the operations called alone (EP-004-S04), an operationId.
export function commandOf(template: string, words: { api: string; operation?: string }): string {
  return template.replace(/\{(api|operation)\}/g, (kept, word: 'api' | 'operation') => (words[word] === undefined ? kept : shellWord(words[word])));
}

// The name of the client of an API, as Foundry derives it for Kiota (EP-004-S02 Q5): each run of letters and digits starts
// with a capital, the rest is dropped, « Api » before a leading digit (« acme-payments » gives « AcmePayments »).
export function clientName(api: string): string {
  const words = (api.match(/[A-Za-z0-9]+/g) ?? []).map(word => word.charAt(0).toUpperCase() + word.slice(1)).join('');
  return /^\d/.test(words) ? `Api${words}` : words;
}

// A card of the panel: chosen among those ready; not proved, it says so and offers nothing.
export type SdkCard = { language: string; title: string; ready: boolean; state: string; line: string };

// What a person copies for the language chosen.
export type SdkCall = {
  title: string;
  command: string;
  // The command of the operations used, an operation of the API as example, and what to replace in it; none when the API
  // names no operation by an operationId.
  operations: { command: string; hint: string } | null;
  // The packages of Kiota: what to do with them, and the command that installs them or the list of what to declare.
  packages: { title: string; install: string | null; list: string[] };
  // The call of the generated .NET client, its comments in the person's language; none in the other languages.
  snippet: string | null;
};

export type SdkLines = {
  cards: SdkCard[];
  // The language whose card is chosen; none when none is ready.
  chosen: string | null;
  call: SdkCall | null;
};

function languageTitle(label: Label, language: string): string {
  return label(`ui.sdk.language.${language}`);
}

// A language is ready once Foundry answers its commands.
type ReadyLanguage = ClientLanguage & { commands: ClientCommands };

function isReady(language: ClientLanguage): language is ReadyLanguage {
  return Boolean(language.commands);
}

// The language chosen: the one the person took while it is ready, else the first ready one.
export function chosenLanguage(generator: ClientGenerator, asked: string | null): ReadyLanguage | null {
  const ready = generator.languages.filter(isReady);
  return ready.find(found => found.language === asked) ?? ready[0] ?? null;
}

// How each package manager writes a package at its version; as Kiota names it when Foundry knows no other way.
const PACKAGE_LINES: Record<string, (found: ClientPackage) => string> = {
  python: found => `${found.name}==${found.version}`,
  java: found => `${found.name}:${found.version}`,
};

function packagesOf(label: Label, { language, packages }: ClientLanguage): SdkCall['packages'] {
  const lineOf = PACKAGE_LINES[language] ?? (found => `${found.name} ${found.version}`);
  const list = packages.map(found => lineOf(found));
  const title = label(`ui.sdk.packages.${language}`);
  return language === 'python' ? { title, install: ['pip install', ...list.map(shellWord)].join(' '), list: [] } : { title, install: null, list };
}

function dotnetCall(label: Label, api: string, mockUrl: string | null): string {
  const name = clientName(api);
  const folder = `src/Generated/${name}`;
  return [
    `// ${label('ui.sdk.snippet.generated', folder)}`,
    ...(mockUrl ? [`// ${label('ui.sdk.snippet.mock', mockUrl)}`] : []),
    'var adapter = new DefaultRequestAdapter(new AnonymousAuthenticationProvider());',
    `var client = new ${name}Client(adapter);`,
  ].join('\n');
}

// The API the panel is about: its name, the address of its mock and one of its operations, as example.
export type SdkApi = { name: string; mockUrl: string | null; operation: string | null };

function callOf(label: Label, { name, mockUrl, operation }: SdkApi, chosen: ReadyLanguage): SdkCall {
  return {
    title: label('ui.sdk.snippet.title', name, label(`ui.sdk.code.${chosen.language}`)),
    command: commandOf(chosen.commands.client, { api: name }),
    operations: operation ? { command: commandOf(chosen.commands.operations, { api: name, operation }), hint: label('ui.sdk.ops.replace', operation) } : null,
    packages: packagesOf(label, chosen),
    snippet: chosen.language === DOTNET ? dotnetCall(label, name, mockUrl) : null,
  };
}

// The panel of the API: its cards, then the commands, the packages and the call of the client in the language chosen.
export function sdkLines(label: Label, api: SdkApi, generator: ClientGenerator, asked: string | null = null): SdkLines {
  const chosen = chosenLanguage(generator, asked);
  return {
    cards: generator.languages.map(({ language, commands }) => ({
      language,
      title: languageTitle(label, language),
      ready: Boolean(commands),
      state: label(commands ? 'ui.sdk.ready' : 'ui.sdk.notProved'),
      line: label(commands ? 'ui.sdk.card' : 'ui.sdk.notProved.card', generator.generator, generator.version),
    })),
    chosen: chosen?.language ?? null,
    call: chosen && callOf(label, api, chosen),
  };
}

export type OriginRow = { name: string; value: string };

// « D'où vient ce code » (EP-004-S02, EP-004-S03, FR-404): the contract and its version in force, the dated summary of its
// audit and its contract / traffic divergences as the catalogue keeps them, never their detail; the generator and its
// version pinned, with the date of its last successful proof in the language chosen, the reference contract and its verified
// examples, « ancienne » beyond the staleness threshold of the portal, or « pas encore éprouvé »; the operations generated, those the person uses
// (EP-004-S04); generated on demand in the repository, its version following the contract's.
export function originRows(label: Label, version: string | null, generator: ClientGenerator | null, entry: CatalogueApi | null = null, asked: string | null = null): OriginRow[] {
  return [
    ...(version ? [{ name: label('ui.sdk.origin.contract'), value: label('ui.sdk.origin.contractValue', version) }] : []),
    ...(entry ? [
      { name: label('ui.sdk.origin.audit'), value: auditText(label, entry.audit) },
      { name: label('ui.sdk.origin.divergences'), value: divergencesText(label, entry.divergences) },
    ] : []),
    ...(generator ? [
      { name: label('ui.sdk.origin.generator'), value: `${generator.generator} ${generator.version}` },
      { name: label('ui.sdk.origin.proof'), value: proofText(label, chosenLanguage(generator, asked)?.proof) },
    ] : []),
    { name: label('ui.sdk.origin.operations'), value: label('ui.sdk.origin.operationsValue') },
    { name: label('ui.sdk.origin.generated'), value: label('ui.sdk.origin.generatedValue') },
    { name: label('ui.sdk.origin.version'), value: label('ui.sdk.origin.versionValue') },
  ];
}

function proofText(label: Label, proof: GeneratorProof | null | undefined): string {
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

// What Foundry checks in each language before it offers it, then what a breaking change and the person's review ask.
const CHECKED: Record<string, string[]> = {
  python: ['ui.sdk.checked.python', 'ui.sdk.checked.breaking.python'],
  java: ['ui.sdk.checked.java', 'ui.sdk.checked.breaking'],
};

export function checkedLines(label: Label, language: string | null): string[] {
  return [...(CHECKED[language ?? DOTNET] ?? ['ui.sdk.checked.aot', 'ui.sdk.checked.breaking']), 'ui.sdk.checked.review'].map(key => label(key));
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
