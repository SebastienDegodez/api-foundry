import { describe, expect, it } from 'vitest';
import { needRows, protocolTable } from './generationNeeds';
import type { Label } from '../../shared/kernel/labels';
import type { CatalogueApi } from '../../shared/kernel/foundry';

const label: Label = (key, ...parameters) => `${key}${parameters.length ? `(${parameters.join(',')})` : ''}`;

describe('zones 2 and 3 of Generate', () => {
  it('give each of the eight results its inputs and where it goes, in label keys', () => {
    const rows = needRows(label);
    expect(rows).toHaveLength(8);
    expect(rows[2]).toEqual({
      key: 'gherkinExamples', result: 'ui.generate.result.gherkinExamples',
      cells: ['ui.generate.needs.required', 'ui.generate.needs.required', 'ui.generate.needs.none', 'ui.generate.needs.no'],
      goes: 'ui.generate.needs.goes.examplesByScenario'
    });
    expect(rows[6]?.cells).toEqual(['ui.generate.needs.required', 'ui.generate.needs.orTraffic',
      'ui.generate.needs.orGherkin', 'ui.generate.needs.no']);
  });

  it('say so before the catalogue answers, with no row', () => {
    expect(protocolTable(label, READING, 0)).toMatchObject({ rows: [], status: 'ui.generate.protocols.apis.reading', paged: false });
  });

  it('say the catalogue is unreadable when Foundry refused it', () => {
    expect(protocolTable(label, { state: 'unread' }, 0)).toMatchObject({ rows: [], status: 'ui.generate.protocols.apis.unread' });
  });

  it('say the catalogue was never read before its first pass', () => {
    expect(protocolTable(label, read([], null), 0)).toMatchObject({ rows: [], status: 'ui.generate.protocols.apis.notYet' });
  });

  it('say Microcks serves no API when the catalogue holds none', () => {
    expect(protocolTable(label, read([]), 0)).toMatchObject({ rows: [], status: 'ui.generate.protocols.apis.none' });
  });

  it('give each API of Microcks its own row with its protocol, REST first as E1.11 orders them, never an API seen only in the traffic', () => {
    const table = protocolTable(label, read([
      api('Order Events', '1.0', 'EVENT'), api('Order API', '1.3', 'REST'), api('Catalog', '2.0', 'GRAPHQL'), api('API Pastry', '2.0', 'REST'),
      { ...api('greenhouse-lab', '0.1.0', 'REST'), proposedContract: { state: 'inReview', at: '2026-12-13T20:54:00Z' } }
    ]), 0);
    expect(table.status).toBe('');
    expect(table.rows.map(row => [row.api, row.protocol])).toEqual([
      ['API Pastry 2.0', 'REST'], ['Order API 1.3', 'REST'], ['Catalog 2.0', 'GRAPHQL'], ['Order Events 1.0', 'EVENT']
    ]);
    expect(table.rows[0]).toMatchObject({ key: 'API Pastry 2.0', tone: 'rest', contract: 'OpenAPI 3.x',
      fromContract: { yes: true, text: 'ui.generate.protocols.yes', detail: '' },
      fromTraffic: { yes: true, text: 'ui.generate.protocols.yes', detail: 'ui.generate.protocols.detail.restBodies' },
      workflow: { yes: true, text: 'ui.generate.protocols.yes' } });
    expect(table.rows[2]).toMatchObject({ contract: 'ui.generate.protocols.graphqlSchema',
      fromContract: { yes: true, text: 'ui.generate.protocols.yes', detail: 'ui.generate.protocols.detail.graphql' },
      fromTraffic: { yes: false, text: 'ui.generate.protocols.no', detail: 'ui.generate.protocols.detail.graphqlTraffic' },
      workflow: { yes: false, text: 'ui.generate.protocols.no' } });
    expect(table.rows[3]).toMatchObject({ contract: 'AsyncAPI 2 / 3',
      fromContract: { yes: true, text: 'ui.generate.protocols.yes', detail: 'ui.generate.protocols.detail.messages' },
      fromTraffic: { yes: false, text: 'ui.generate.protocols.no', detail: 'ui.generate.protocols.detail.notInTraces' },
      workflow: { yes: false, text: 'ui.generate.protocols.no' } });
  });

  it('say that the examples of a gRPC service come from its contract, never from the traffic, whose traces hold no message', () => {
    const table = protocolTable(label, read([api('RefundService', 'v1', 'GRPC'), api('Order Events', '1.0', 'EVENT')]), 0);
    expect(table.rows.map(row => row.protocol)).toEqual(['EVENT', 'GRPC']);
    expect(table.rows[1]).toMatchObject({ tone: 'grpc', contract: 'ui.generate.protocols.grpcProto',
      fromContract: { yes: true, text: 'ui.generate.protocols.yes', detail: 'ui.generate.protocols.detail.grpc' },
      fromTraffic: { yes: false, text: 'ui.generate.protocols.no', detail: 'ui.generate.protocols.detail.notInTraces' },
      workflow: { yes: false, text: 'ui.generate.protocols.no' } });
  });

  it('show no row for a protocol the table does not know', () => {
    expect(protocolTable(label, read([api('Pricing', '1.0', 'SOAP')]), 0)).toMatchObject({ rows: [], status: 'ui.generate.protocols.apis.none' });
  });

  it('page the whole table five rows at a time, the page kept inside its bounds', () => {
    const twelve = Array.from({ length: 12 }, (_, index) => api(`API ${String(index + 1).padStart(2, '0')}`, '1.0', 'REST'));
    const first = protocolTable(label, read(twelve), 0);
    expect(first).toMatchObject({ paged: true, page: 0, pages: 3, previous: false, next: true,
      range: 'ui.generate.protocols.apis.range(1,5,12)' });
    expect(first.rows.map(row => row.api)).toEqual(['API 01 1.0', 'API 02 1.0', 'API 03 1.0', 'API 04 1.0', 'API 05 1.0']);
    const last = protocolTable(label, read(twelve), 2);
    expect(last).toMatchObject({ page: 2, previous: true, next: false, range: 'ui.generate.protocols.apis.range(11,12,12)' });
    expect(last.rows.map(row => row.api)).toEqual(['API 11 1.0', 'API 12 1.0']);
    expect(protocolTable(label, read(twelve), 9).page).toBe(2);
    expect(protocolTable(label, read(twelve), -3).page).toBe(0);
    expect(protocolTable(label, read(twelve.slice(0, 5)), 0)).toMatchObject({ paged: false, pages: 1 });
  });
});

const READING = { state: 'reading' } as const;

const api = (name: string, version: string, protocol: string): CatalogueApi =>
  ({ name, version, protocol, owner: { kind: 'common', teams: [] } });

const read = (apis: CatalogueApi[], verifiedAt: string | null = '2026-12-13T22:18:00Z') => ({
  state: 'read' as const,
  catalogue: { apis, verifiedAt, ageMinutes: 0, stale: false, protocols: ['REST', 'EVENT', 'GRAPHQL'], recentChanges: [] }
});
