// The page « La CLI de vos API » (FR-501, FR-502) as pure functions: the APIs and the operations « foundry call » takes,
// the command that calls one of them on the mock of its API, written from a reviewed example of the catalogue, and the line
// the command line prints when the mock answers with that example. Nothing is invented: without such an example, no command.
import type { ApiPage, Catalogue, CatalogueApi, ExampleRequest, OperationField, OperationPage } from '../../shared/kernel/foundry';
import { exampleOperation } from '../../shared/kernel/apiFacts';
import type { Label } from '../../shared/kernel/labels';
import type { CliGateway } from './CliGateway';

// The APIs the command line calls: REST, owned by a team. An API without owner is not called (A4.2).
export async function readCallableApis(gateway: Pick<CliGateway, 'catalogue'>): Promise<CatalogueApi[]> {
  const catalogue: Catalogue = await gateway.catalogue({ scope: 'all', protocol: null });
  return catalogue.apis.filter(api => api.protocol === 'REST' && api.owner.kind === 'team');
}

// The API the page opens on: the first with reviewed examples, else the first.
export function firstApi(apis: CatalogueApi[]): string | null {
  return (apis.find(api => (api.examples?.reviewed ?? 0) > 0) ?? apis[0])?.name ?? null;
}

export async function readApi(gateway: Pick<CliGateway, 'apiPage'>, api: string): Promise<{ page: ApiPage; operation: string | null }> {
  const page = await gateway.apiPage(api);
  return { page, operation: exampleOperation(page) };
}

export async function readOperation(gateway: Pick<CliGateway, 'operationPage'>, api: string, operation: string): Promise<OperationPage | null> {
  return (await gateway.operationPage(api, operation)).operation;
}

// A call as the terminal shows it: the command, and the answer printed; no answer when Foundry did not keep the example's.
export type CallExample = { command: string; answer: string | null };

// The call of the first nominal reviewed example the command line can write; none without one.
export function callExample(api: string, operation: OperationPage | null): CallExample | null {
  for (const example of operation?.trial?.examples ?? []) {
    const command = operation && example.kind === 'nominal' ? commandOf(api, operation, example.request) : null;
    if (operation && command) {
      const exchange = operation.examples?.reviewed.find(reviewed => reviewed.example === example.example)?.exchange;
      return { command, answer: exchange?.status && exchange.response !== null ? answerLine(exchange.status, exchange.response) : null };
    }
  }
  return null;
}

// The names Foundry's own options have: a field of the contract named so is written after « -- ».
const FOUNDRY_OPTIONS = ['foundry-url', 'team-space-id', 'help', 'version'];
const HEADERS_OF_THE_CLIENT = ['accept', 'content-type', 'authorization'];

type Given = { name: string; value: string };

// « foundry call <api> <operation> <values of the path> --field value… », the fields in the order of the contract; null when
// the request has a value the command line cannot write.
function commandOf(api: string, operation: OperationPage, request: ExampleRequest): string | null {
  const values = pathValues(operation.key, request.path);
  const fields = givenFields(operation.fields, request);
  if (!values || !fields || values.some(value => value.startsWith('-'))) {
    return null;
  }
  const words = [api, operation.operation, ...values,
    ...(fields.some(field => FOUNDRY_OPTIONS.includes(field.name)) ? ['--'] : []),
    ...fields.flatMap(({ name, value }) => (value.startsWith('--') ? [`--${name}=${value}`] : [`--${name}`, value]))];
  return words.some(word => /\p{Cc}/u.test(word)) ? null : ['foundry', 'call', ...words.map(quoted)].join(' ');
}

// A word of the command as a shell reads it: as it is, or between single quotes.
function quoted(word: string): string {
  return /^[\w@%+=:,./-]+$/.test(word) ? word : `'${word.replaceAll("'", `'\\''`)}'`;
}

// The values the path of the request gives the parameters of the operation (« POST /payments/{paymentId}/refunds »).
function pathValues(key: string, path: string): string[] | null {
  const template = key.slice(key.indexOf(' ') + 1).split('/');
  const segments = path.split('/');
  if (template.length !== segments.length) {
    return null;
  }
  try {
    return template.flatMap((part, index) => (/^\{[^}]+\}$/.test(part) ? [decodeURIComponent(segments[index] ?? '')] : []));
  } catch {
    return null;
  }
}

function givenFields(fields: OperationField[], request: ExampleRequest): Given[] | null {
  const body = bodyOf(request.body);
  if (body === undefined) {
    return null;
  }
  const query = new URLSearchParams(request.query);
  const headers = new Map(Object.entries(request.headers).map(([name, value]) => [name.toLowerCase(), value]));
  return fields.filter(field => isTyped(field, fields)).flatMap(field => valuesOf(field, { query, headers, body }).map(value => ({ name: field.name, value })));
}

// Whether the command line takes the field itself: neither a parameter of the path, nor an object typed member by member,
// nor a member of the items of an array, nor a header the client writes.
function isTyped(field: OperationField, fields: OperationField[]): boolean {
  return ['query', 'header', 'body'].includes(field.place) && !field.name.includes('[].')
    && !(field.place === 'header' && HEADERS_OF_THE_CLIENT.includes(field.name.toLowerCase()))
    && !fields.some(other => other.place === field.place && other.name.startsWith(`${field.name}.`));
}

function valuesOf(field: OperationField, request: { query: URLSearchParams; headers: Map<string, string>; body: unknown }): string[] {
  if (field.place === 'query') {
    return request.query.getAll(field.name);
  }
  if (field.place === 'header') {
    const value = request.headers.get(field.name.toLowerCase());
    return value === undefined ? [] : [value];
  }
  const value = field.name.split('.').reduce<unknown>((inner, name) => (isObject(inner) ? inner[name] : undefined), request.body);
  if (value === undefined || value === null) {
    return [];
  }
  return Array.isArray(value) && !['object', 'array', null].includes(field.type.items) ? value.map(asTyped) : [asTyped(value)];
}

const isObject = (value: unknown): value is Record<string, unknown> => typeof value === 'object' && value !== null && !Array.isArray(value);
const asTyped = (value: unknown): string => (typeof value === 'string' ? value : JSON.stringify(value));

// The body as JSON, null when the request has none, undefined when it is not JSON.
function bodyOf(body: string): unknown {
  if (body === '') {
    return null;
  }
  try {
    return JSON.parse(body) as unknown;
  } catch {
    return undefined;
  }
}

// The answer as « foundry call » prints it: the status, each field by its path, a list by its count, then the target.
export function answerLine(status: string, body: string): string {
  const json = bodyOf(body);
  const facts = json === undefined || body === '' ? body.trim() : factsOf('', json).join(' · ');
  return [status, facts, '(mock)'].filter(part => part !== '').join(' ')
    .replace(/[\p{Cc}\p{Cf}\p{Zl}\p{Zp}\p{Cs}]/gu, character => [...character].map(unit => `\\u${unit.charCodeAt(0).toString(16).toUpperCase().padStart(4, '0')}`).join(''));
}

function factsOf(path: string, value: unknown): string[] {
  if (isObject(value) && Object.keys(value).length > 0) {
    return Object.entries(value).flatMap(([name, member]) => factsOf(path ? `${path}.${name}` : name, member));
  }
  const text = Array.isArray(value) ? `[${value.length}]` : asTyped(value);
  return [path ? `${path} ${text}` : text];
}

export type Fact = { name: string; value: string };

// « Ce que la CLI apporte »: what is delivered, and nothing announced.
export function benefits(label: Label): Fact[] {
  return ['mock', 'one', 'names', 'exit'].map(key => ({ name: label(`ui.cli.brings.${key}`), value: label(`ui.cli.brings.${key}.value`) }));
}

// « D'où vient cette CLI »: the contracts it reads, how many APIs it calls, and whose rights it has.
export function origins(label: Label, apis: number): Fact[] {
  return [
    { name: label('ui.cli.origin.contracts'), value: label(apis === 1 ? 'ui.cli.origin.contracts.one' : 'ui.cli.origin.contracts.many', apis) },
    { name: label('ui.cli.origin.values'), value: label('ui.cli.origin.values.value') },
    { name: label('ui.cli.origin.access'), value: label('ui.cli.origin.access.value') }
  ];
}
