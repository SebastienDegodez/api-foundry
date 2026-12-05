// Ported from foundry-app/src/main/webui/src/lib/generationNeeds.test.js by scripts/migration/svelte2react.mjs
import { describe, expect, it } from 'vitest';
import { needRows, protocolRows } from './generationNeeds';
import type { Label } from './labels';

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
    const rows = protocolRows(label);
    expect(rows.map((row) => row.protocol)).toEqual(['REST', 'GRAPHQL', 'EVENT', 'GRPC', 'A2A']);
    expect(rows[0]).toMatchObject({ contract: 'OpenAPI 3.x', workflows: 'Arazzo', phase: 'T1', later: false,
      fromTraffic: { yes: true, text: 'ui.generate.protocols.yes', detail: 'ui.generate.protocols.detail.restBodies' } });
    expect(rows[1]?.contract).toBe('ui.generate.protocols.graphqlSchema');
    expect(rows[2]?.fromTraffic).toEqual({ yes: false, text: 'ui.generate.protocols.setAside', detail: '' });
    expect(rows[4]).toMatchObject({ workflows: '—', phase: 'ui.generate.protocols.later', later: true });
  });
});
