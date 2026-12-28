import { describe, expect, it } from 'vitest';
import type { ExampleRequest, FieldRules, OperationField } from '../../shared/kernel/foundry';
import { changesOf, departureOf, requestWith, trialFields } from './trialValues';

const label = (key: string, ...parameters: unknown[]) => [key.replace('ui.operations.', ''), ...parameters].join('|');
const noRules: FieldRules = { values: [], minimum: null, maximum: null, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null };
const field = (place: string, name: string, kind: string | null, more: { required?: boolean; rules?: Partial<FieldRules>; items?: string } = {}): OperationField =>
  ({ name, place, type: { kind, items: more.items ?? null, format: null, unit: null }, required: more.required ?? false, rules: { ...noRules, ...more.rules } });

const KEY = 'POST /v{version}/payments/{paymentId}/refunds';
const FIELDS = [
  field('path', 'paymentId', 'string', { required: true }),
  field('query', 'mode', 'string', { rules: { values: ['full', 'light'] } }), field('query', 'page', 'integer', { required: true }), field('query', 'lang', 'string'),
  field('body', 'amount', 'integer', { rules: { minimum: { value: '1', exclusive: false }, maximum: { value: '100', exclusive: true } } }),
  field('body', 'rate', 'number'), field('body', 'full', 'boolean'), field('body', 'note', 'string', { rules: { minLength: 1, maxLength: 3 } }),
  field('body', 'tags', 'array', { items: 'integer' }), field('body', 'lines[].sku', 'string')
];
const request = (more: Partial<ExampleRequest> = {}): ExampleRequest => ({
  method: 'POST', path: '/v1/payments/pay%201/refunds', query: 'mode=full&tag=a&tag=b+c&page=1', headers: {},
  body: '{ "amount": 50, "rate": 1.50, "full": true, "note": "ok", "tags": [7], "lines": [{"sku": "A"}], "big": 12345678901234567890 }', ...more
});
const fieldsOf = (given = request()) => trialFields(KEY, given, FIELDS);
const idOf = (name: string, given = request()) => fieldsOf(given).find(shown => shown.name === name)!.id;
const changed = (values: Record<string, string>, given = request()) =>
  changesOf(given, fieldsOf(given), Object.fromEntries(Object.entries(values).map(([name, value]) => [idOf(name, given), value])));
const departure = (name: string, value: string, given = request()) =>
  departureOf(label, fieldsOf(given).find(shown => shown.name === name)!, { [idOf(name, given)]: value });

describe('the values of a trial', () => {
  it('are those of the path, of the query string with what the contract adds, and of the body, as a person reads them', () => {
    expect(fieldsOf().map(({ place, name, written }) => [place, name, written])).toEqual([
      ['path', 'version', '1'], ['path', 'paymentId', 'pay 1'],
      ['query', 'mode', 'full'], ['query', 'tag', 'a'], ['query', 'tag', 'b c'], ['query', 'page', '1'], ['query', 'lang', ''],
      ['body', 'amount', '50'], ['body', 'rate', '1.50'], ['body', 'full', 'true'], ['body', 'note', 'ok'], ['body', 'tags[0]', '7'], ['body', 'lines[0].sku', 'A'],
      ['body', 'big', '12345678901234567890']
    ]);
  });

  it.each([
    ['a text', 'a=1&b=2'], ['a lone value', '"x"'], ['nothing to change', '{}'], ['too many values', JSON.stringify(Array.from({ length: 61 }, (_, index) => index))]
  ])('take a body of %s whole', (_, body) => {
    const given = request({ path: '/elsewhere', query: '', body });
    expect(trialFields('POST /x/{id}/y', given, []).map(({ place, written }) => [place, written])).toEqual([['body', body]]);
    expect(changesOf(given, trialFields('POST /x/{id}/y', given, []), { body: 'other' })).toEqual({ body: 'other' });
  });

  it('are none in a request without any, and keep a path that is not escaped as it should be', () => {
    expect(trialFields('GET /health', request({ path: '/health', query: '', body: '' }), [])).toEqual([]);
    expect(trialFields('GET /p/{id}', request({ path: '/p/50%', query: '', body: '' }), [])[0]!.written).toBe('50%');
  });

  it('send nothing while nothing changed, even once a value is written back', () => {
    expect([changed({}), changed({ amount: '50', mode: 'full' })]).toEqual([null, null]);
  });

  it('send only the part changed, every other character of the body as it was', () => {
    expect(changed({ paymentId: 'a/é' })).toEqual({ path: { paymentId: 'a/é' } });
    expect(changed({ amount: '7', 'lines[0].sku': 'B"' })).toEqual(
      { body: '{ "amount": 7, "rate": 1.50, "full": true, "note": "ok", "tags": [7], "lines": [{"sku": "B\\""}], "big": 12345678901234567890 }' });
  });

  it('send the whole query string once one of its values changed, without what was cleared nor what stays absent', () => {
    expect(changed({ mode: '' })).toEqual({ query: [{ name: 'tag', value: 'a' }, { name: 'tag', value: 'b c' }, { name: 'page', value: '1' }] });
    expect(changed({ lang: 'fr' })!.query!.map(({ name }) => name)).toEqual(['mode', 'tag', 'tag', 'page', 'lang']);
    expect(changed({ lang: 'fr' }, request({ query: 'flag=' }))!.query![0]).toEqual({ name: 'flag', value: '' });
  });

  it.each([
    ['amount', 'abc', '"abc"'], ['amount', ' 12 ', '12'], ['amount', 'null', 'null'], ['amount', '012', '"012"'], ['note', '12', '"12"'], ['note', 'null', '"null"'],
    ['full', 'false', 'false'], ['big', '-1.5e3', '-1.5e3'], ['big', 'x', '"x"']
  ])('write %s « %s » as %s in the body', (name, value, written) => {
    expect(changed({ [name]: value })!.body).toContain(`"${name}": ${written}`);
  });

  it('are shown in the request as they leave', () => {
    const shown = requestWith(KEY, request(), { path: { paymentId: 'a b' }, query: [{ name: 'q', value: 'é&' }], body: 'x' });
    expect([shown.path, shown.query, shown.body]).toEqual(['/v1/payments/a%20b/refunds', 'q=%C3%A9%26', 'x']);
    expect(requestWith(KEY, request(), null)).toEqual(request());
  });

  it('are escaped in it as Foundry sends them, half a character included', () => {
    expect(requestWith(KEY, request(), { path: { paymentId: "a(b)*'!" } }).path).toBe('/v1/payments/a%28b%29%2A%27%21/refunds');
    expect(requestWith(KEY, request(), { query: [{ name: 'q', value: 'é\ud800😀' }] }).query).toBe('q=%C3%A9%EF%BF%BD%F0%9F%98%80');
  });

  it('leave no type of a body once it is cleared', () => {
    const headers = { 'Content-Type': 'text/plain', 'X-Trace': '1' };
    expect(requestWith(KEY, request({ headers }), { body: '' }).headers).toEqual({ 'X-Trace': '1' });
    expect(requestWith(KEY, request({ headers }), { body: 'x' }).headers).toEqual(headers);
  });
});

describe('what the contract expects in place of a value', () => {
  it('compares two integers to the last digit', () => {
    const id = field('query', 'id', 'integer', { rules: { maximum: { value: '9223372036854775807', exclusive: false } } });
    const [shown] = trialFields('GET /p', request({ path: '/p', query: 'id=1', body: '' }), [id]);
    expect(['9223372036854775807', '9223372036854775808'].map(value => departureOf(label, shown!, { [shown!.id]: value }) === null)).toEqual([true, false]);
  });

  it.each([
    ['amount', 'abc', 'try.expected.integer|amount'], ['page', ' 2 ', 'try.expected.integer|page'], ['amount', '1.5', 'try.expected.integer|amount'], ['amount', '', 'try.expected.integer|amount'],
    ['rate', 'x', 'try.expected.number|rate'], ['full', 'yes', 'try.expected.boolean|full'], ['tags[0]', 'x', 'try.expected.integer|tags[0]'],
    ['amount', '0', 'try.expected.rule|amount|rule.atLeast|1 | rule.below|100'], ['amount', '100', 'try.expected.rule|amount|rule.atLeast|1 | rule.below|100'],
    ['mode', 'other', 'try.expected.rule|mode|rule.values|full, light'], ['note', 'long', 'try.expected.rule|note|rule.length.between|1|3'],
    ['paymentId', '', 'try.expected.required|paymentId'], ['version', '', 'try.expected.required|version'], ['page', '', 'try.expected.required|page']
  ])('%s « %s »: %s', (name, value, told) => {
    const separated = (key: string, ...parameters: unknown[]) => (key === 'ui.operations.separator' ? ' | ' : label(key, ...parameters));
    expect(departureOf(separated, fieldsOf().find(shown => shown.name === name)!, { [idOf(name)]: value })).toBe(told);
  });

  it.each([['amount', '1'], ['amount', ' 99 '], ['rate', '2'], ['full', 'false'], ['mode', 'light'], ['mode', ''], ['lang', 'fr'], ['note', 'éèà'], ['big', 'x'], ['amount', '50']])(
    'nothing of %s « %s »', (name, value) => expect(departure(name, value)).toBeNull());

  it('says that a body written whole is no longer JSON, and nothing of one that never was', () => {
    const whole = (body: string, value: string) => {
      const given = request({ body });
      return departureOf(label, fieldsOf(given).at(-1)!, { body: value });
    };
    expect([whole('[]', '[1'), whole('[]', '[1]'), whole('a=1', 'a=2')]).toEqual(['try.expected.json|try.wholeBody', null, null]);
  });
});
