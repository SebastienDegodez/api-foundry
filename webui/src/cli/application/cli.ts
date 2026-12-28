// The page « La CLI de vos API » (FR-501, FR-502) as pure functions: the APIs and the operations « foundry call » takes,
// the command that calls one of them on the mock of its API, written from a reviewed example of the catalogue, and the line
// the command line prints when the mock answers with that example. Nothing is invented: without such an example, no command.
import type { ApiPage, Catalogue, CatalogueApi, ExampleRequest, OperationField, OperationPage } from '../../shared/kernel/foundry';
import { exampleOperation } from '../../shared/kernel/apiFacts';
import type { Label } from '../../shared/kernel/labels';
import { shellWord } from '../../shared/kernel/shell';
import type { CliGateway } from './CliGateway';

// The APIs of the team spaces of the person, among those the command line calls: how many, and the spaces.
export type MyApis = { count: number; teams: string[] };

// The APIs the command line calls: REST, owned by a team, and those that are the person's. An API without owner is not called
// (A4.2), so it is in neither.
export async function readCallableApis(gateway: Pick<CliGateway, 'catalogue'>): Promise<{ apis: CatalogueApi[]; mine: MyApis }> {
  const catalogue: Catalogue = await gateway.catalogue({ scope: 'all', protocol: null });
  const apis = catalogue.apis.filter(api => api.protocol === 'REST' && api.owner.kind === 'team');
  const teams = catalogue.myTeams ?? [];
  const spaces = new Set(teams);
  return { apis, mine: { count: apis.filter(api => api.owner.teams.some(team => spaces.has(team))).length, teams } };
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

// The command that describes the operation as JSON, before any call. It needs no example.
export function schemaCommand(api: string, operation: string): string {
  return ['foundry', 'call', shellWord(api), shellWord(operation), '--schema'].join(' ');
}

// The names Foundry's own options have: a field of the contract named so is written after « -- ».
const FOUNDRY_OPTIONS = new Set(['json', 'foundry-url', 'team-space-id', 'target', 'allow-write', 'schema', 'help', 'version']);
const HEADERS_OF_THE_CLIENT = new Set(['accept', 'content-type', 'authorization']);

type Given = { name: string; value: string };

// « foundry call <api> <operation> <values of the path> --field value… », the fields in the order of the contract; null when
// the command line cannot write the whole request: the command would then not get the answer shown beside it.
function commandOf(api: string, operation: OperationPage, request: ExampleRequest): string | null {
  const values = pathValues(operation.key, request.path);
  const fields = givenFields(operation.fields, request);
  if (!values || !fields || values.some(value => value.startsWith('-'))) {
    return null;
  }
  const words = [api, operation.operation, ...values,
    ...(fields.some(field => FOUNDRY_OPTIONS.has(field.name)) ? ['--'] : []),
    ...fields.flatMap(({ name, value }) => (value.startsWith('--') ? [`--${name}=${value}`] : [`--${name}`, value]))];
  return words.some(word => /\p{Cc}/u.test(word)) ? null : ['foundry', 'call', ...words.map(shellWord)].join(' ');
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

type Sent = { query: URLSearchParams; headers: Map<string, string>; body: unknown };

function givenFields(fields: OperationField[], request: ExampleRequest): Given[] | null {
  const body = bodyOf(request.body);
  if (body === undefined || (body !== null && !isObject(body)) || fields.some(field => field.place === 'cookie' && field.required)) {
    return null;
  }
  const sent: Sent = { query: new URLSearchParams(request.query), headers: new Map(Object.entries(request.headers).map(([name, value]) => [name.toLowerCase(), value])), body };
  const filled = fields.filter(field => isTyped(field, fields)).map(field => ({ field, values: valuesOf(field, sent) }));
  const given = filled.filter(({ values }) => values.length > 0);
  return isWhole(given.map(({ field }) => field), sent) && !filled.some(({ field, values }) => field.required && values.length === 0 && isAwaited(field, fields, sent))
    ? given.flatMap(({ field, values }) => values.map(value => ({ name: field.name, value })))
    : null;
}

// Whether these fields carry the whole query and body, each under a name of its own.
function isWhole(given: OperationField[], sent: Sent): boolean {
  const names = given.map(field => field.name);
  const query = given.filter(field => field.place === 'query').map(field => field.name);
  const body = given.filter(field => field.place === 'body').map(field => field.name);
  return new Set(names).size === names.length && [...sent.query.keys()].every(name => query.includes(name)) && isCarried(sent.body ?? {}, '', body);
}

// Whether each member of the body is one of these fields, or an object whose members are.
function isCarried(value: unknown, path: string, names: string[]): boolean {
  return names.includes(path) || (isObject(value) && (path === '' || Object.keys(value).length > 0)
    && Object.entries(value).every(([name, member]) => !name.includes('.') && isCarried(member, path === '' ? name : `${path}.${name}`, names)));
}

// Whether a required field is asked: a member of an object the example leaves out is not.
function isAwaited(field: OperationField, fields: OperationField[], sent: Sent): boolean {
  return fields.filter(parent => parent.place === field.place && field.name.startsWith(`${parent.name}.`))
    .every(parent => parent.required || memberOf(sent.body, parent.name) !== undefined);
}

// Whether the command line takes the field itself: neither a parameter of the path, nor an object typed member by member,
// nor a member of the items of an array, nor a header the client writes.
function isTyped(field: OperationField, fields: OperationField[]): boolean {
  return ['query', 'header', 'body'].includes(field.place) && !field.name.includes('[].')
    && !(field.place === 'header' && HEADERS_OF_THE_CLIENT.has(field.name.toLowerCase()))
    && !fields.some(other => other.place === field.place && other.name.startsWith(`${field.name}.`));
}

// The values the request gives the field, as they are typed; none for one that cannot be: null, a list with null in it, a
// number only an exponent writes.
function valuesOf(field: OperationField, request: Sent): string[] {
  if (field.place === 'query') {
    return request.query.getAll(field.name);
  }
  if (field.place === 'header') {
    const value = request.headers.get(field.name.toLowerCase());
    return value === undefined ? [] : [value];
  }
  const value = memberOf(request.body, field.name);
  const values = Array.isArray(value) && !['object', 'array', null].includes(field.type.items) ? value : [value];
  return values.every(isWritable) ? values.map(asTyped) : [];
}

const memberOf = (body: unknown, path: string): unknown => path.split('.').reduce<unknown>((inner, name) => (isObject(inner) ? inner[name] : undefined), body);
const isWritable = (value: unknown): boolean => value !== undefined && value !== null && !(typeof value === 'number' && String(value).includes('e'));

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

// What would act on a terminal, shown by its code.
const codeOf = (character: string): string =>
  [...new Array(character.length).keys()].map(unit => String.raw`\u` + character.charCodeAt(unit).toString(16).toUpperCase().padStart(4, '0')).join('');

// The answer as « foundry call » prints it: the status, each field by its path, a list by its count, then the target.
export function answerLine(status: string, body: string): string {
  const json = bodyOf(body);
  const facts = json === undefined || body === '' ? [body.trim()] : factsOf('', json);
  const line = [status, ...facts].filter(part => part !== '').join(' · ');
  return `${line} (mock)`.replace(/[\p{Cc}\p{Cf}\p{Zl}\p{Zp}\p{Cs}]/gu, codeOf);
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
  return ['mock', 'one', 'discover', 'names'].map(key => ({ name: label(`ui.cli.brings.${key}`), value: label(`ui.cli.brings.${key}.value`) }));
}

// « Lire la réponse »: the two forms of the answer, the line by default and the document of « --json » (FR-503).
export function outputs(label: Label): Fact[] {
  return ['line', 'json'].map(form => ({ name: label(`ui.cli.output.${form}`), value: label(`ui.cli.output.${form}.value`) }));
}

// « Codes de sortie »: what each exit code of « foundry call » says of the call, so that a script reads the code alone.
export function exitCodes(label: Label): Fact[] {
  return ['0', '1', '2', '3'].map(code => ({ name: code, value: label(`ui.cli.exit.${code}`) }));
}

// « D'où vient cette CLI »: how many APIs of the person's team spaces it calls, each space named, where the command shown
// comes from, whose rights it has, and that it writes outside the mock only when asked to (FR-506). The APIs are left out until the catalogue is read.
export function origins(label: Label, mine: MyApis | null): Fact[] {
  return [
    ...(mine ? [{ name: label('ui.cli.origin.contracts'), value: contractsOf(label, mine) }] : []),
    { name: label('ui.cli.origin.values'), value: label('ui.cli.origin.values.value') },
    { name: label('ui.cli.origin.access'), value: label('ui.cli.origin.access.value') },
    { name: '--allow-write', value: label('ui.cli.origin.write') }
  ];
}

function contractsOf(label: Label, { count, teams }: MyApis): string {
  if (teams.length === 0) {
    return label('ui.cli.origin.contracts.none');
  }
  const last = teams.at(-1);
  const named = teams.length === 1 ? last : `${teams.slice(0, -1).join(', ')} ${label('ui.cli.origin.contracts.and')} ${last}`;
  return label(count === 1 ? 'ui.cli.origin.contracts.one' : 'ui.cli.origin.contracts.many', count, named);
}
