// The « SDK » panel of an API (FR-401, FR-410, FR-411, EP-004-S02) as pure functions: one card per language delivered,
// .NET only, « prêt » once its client is proven against the mock in Foundry's CI; the command that has Kiota generate the
// typed client in the person's repository, copied as it is; the packages of Kiota to add to the .NET project, the same for
// every API; a call of the generated client, aimed at the mock by default; where the client comes from and what is checked
// before release. No package of an API is published: the code is generated in the person's repository and reviewed there.
import type { ApiPage, ClientGenerator, ClientPackage } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { SdkGateway } from './SdkGateway';

// What the panel reads: the generator and the page of the API, each on its own, so that one failing leaves the other.
export async function readClientGenerator(gateway: Pick<SdkGateway, 'clientGenerator'>): Promise<ClientGenerator> {
  return gateway.clientGenerator();
}

export async function readApiPage(gateway: Pick<SdkGateway, 'apiPage'>, name: string): Promise<ApiPage> {
  return gateway.apiPage(name);
}

// The command of the command line that generates the client of the API in a language, as the person types it.
export function generateCommand(api: string, language: string): string {
  return `foundry client generate ${api} --lang ${language}`;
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

// The panel of the API of that name: its cards, the command of the language chosen, the packages and the call of its client.
export function sdkLines(label: Label, api: string, mockUrl: string | null, generator: ClientGenerator): SdkLines {
  const chosen = generator.languages[0] ?? null;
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
    command: generateCommand(api, chosen?.language ?? 'csharp'),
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

// « D'où vient ce client »: the contract and its version in force, the generator and its version, generated on demand in
// the repository, its version following the contract's; then what is checked before release.
export function originRows(label: Label, version: string | null, generator: ClientGenerator | null): OriginRow[] {
  return [
    ...(version ? [{ name: label('ui.sdk.origin.contract'), value: label('ui.sdk.origin.contractValue', version) }] : []),
    ...(generator ? [{ name: label('ui.sdk.origin.generator'), value: `${generator.generator} ${generator.version}` }] : []),
    { name: label('ui.sdk.origin.generated'), value: label('ui.sdk.origin.generatedValue') },
    { name: label('ui.sdk.origin.version'), value: label('ui.sdk.origin.versionValue') },
  ];
}

export function checkedLines(label: Label): string[] {
  return [label('ui.sdk.checked.aot'), label('ui.sdk.checked.breaking'), label('ui.sdk.checked.review')];
}
