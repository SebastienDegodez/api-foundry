import { describe, expect, it } from 'vitest';
import { needRows, protocolRows } from './generationNeeds';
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

  it('list the protocols in the order of E1.11, REST first, A2A later', () => {
    const rows = protocolRows(label, READING, {});
    expect(rows.map((row) => row.protocol)).toEqual(['REST', 'GRAPHQL', 'EVENT', 'GRPC', 'A2A']);
    expect(rows[0]).toMatchObject({ contract: 'OpenAPI 3.x', workflows: 'Arazzo', phase: 'T1', later: false,
      fromTraffic: { yes: true, text: 'ui.generate.protocols.yes', detail: 'ui.generate.protocols.detail.restBodies' } });
    expect(rows[1]?.contract).toBe('ui.generate.protocols.graphqlSchema');
    expect(rows[2]?.fromTraffic).toEqual({ yes: false, text: 'ui.generate.protocols.setAside', detail: '' });
    expect(rows[4]).toMatchObject({ workflows: '—', phase: 'ui.generate.protocols.later', later: true });
  });

  it('show no API before the catalogue answers, and say so', () => {
    const rows = protocolRows(label, READING, {});
    expect(rows[0]?.apis).toMatchObject({ names: [], status: 'ui.generate.protocols.apis.reading', paged: false });
  });

  it('say the catalogue is unreadable when Foundry refused it', () => {
    const rows = protocolRows(label, { state: 'unread' }, {});
    expect(rows[0]?.apis).toMatchObject({ names: [], status: 'ui.generate.protocols.apis.unread' });
  });

  it('say the catalogue was never read before its first pass', () => {
    const rows = protocolRows(label, read([], null), {});
    expect(rows[0]?.apis).toMatchObject({ names: [], status: 'ui.generate.protocols.apis.notYet' });
  });

  it('list the APIs Microcks serves under each protocol, by name, never an API seen only in the traffic', () => {
    const rows = protocolRows(label, read([
      api('Order API', '1.3', 'REST'), api('API Pastry', '2.0', 'REST'), api('Catalog', '2.0', 'GRAPHQL'),
      { ...api('greenhouse-lab', '0.1.0', 'REST'), proposedContract: { state: 'inReview', at: '2026-12-13T20:54:00Z' } }
    ]), {});
    expect(rows[0]?.apis).toMatchObject({ names: ['API Pastry 2.0', 'Order API 1.3'], status: '', paged: false });
    expect(rows[1]?.apis.names).toEqual(['Catalog 2.0']);
    expect(rows[2]?.apis).toMatchObject({ names: [], status: 'ui.generate.protocols.apis.none' });
  });

  it('say Foundry does not read the gRPC and A2A APIs of Microcks yet', () => {
    const rows = protocolRows(label, read([api('Pricing', '1.0', 'GRPC')]), {});
    expect(rows[3]?.apis).toMatchObject({ names: [], status: 'ui.generate.protocols.apis.notListed' });
    expect(rows[4]?.apis.status).toBe('ui.generate.protocols.apis.notListed');
  });

  it('page the APIs of a protocol five at a time, the page kept inside its bounds', () => {
    const twelve = Array.from({ length: 12 }, (_, index) => api(`API ${String(index + 1).padStart(2, '0')}`, '1.0', 'REST'));
    const first = protocolRows(label, read(twelve), {})[0]?.apis;
    expect(first).toMatchObject({ paged: true, page: 0, pages: 3, previous: false, next: true,
      range: 'ui.generate.protocols.apis.range(1,5,12)' });
    expect(first?.names).toEqual(['API 01 1.0', 'API 02 1.0', 'API 03 1.0', 'API 04 1.0', 'API 05 1.0']);
    const last = protocolRows(label, read(twelve), { REST: 2 })[0]?.apis;
    expect(last).toMatchObject({ page: 2, previous: true, next: false, range: 'ui.generate.protocols.apis.range(11,12,12)',
      names: ['API 11 1.0', 'API 12 1.0'] });
    expect(protocolRows(label, read(twelve), { REST: 9 })[0]?.apis.page).toBe(2);
    expect(protocolRows(label, read(twelve), { REST: -3 })[0]?.apis.page).toBe(0);
  });
});

const READING = { state: 'reading' } as const;

const api = (name: string, version: string, protocol: string): CatalogueApi =>
  ({ name, version, protocol, owner: { kind: 'common', teams: [] } });

const read = (apis: CatalogueApi[], verifiedAt: string | null = '2026-12-13T22:18:00Z') => ({
  state: 'read' as const,
  catalogue: { apis, verifiedAt, ageMinutes: 0, stale: false, protocols: ['REST', 'EVENT', 'GRAPHQL'], recentChanges: [] }
});
