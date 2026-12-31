import { describe, expect, it } from 'vitest';
import { labelOf } from '../../shared/kernel/labels';
import { aDivergenceFollowUps, aDivergenceList, anAuditOverview } from '../../testing/fakeFoundryApi';
import { waitingFindings, type FindingSources } from './waitingFindings';

const labels = {
  'ui.audit.type.security': 'Security', 'ui.audit.type.design': 'Design', 'ui.audit.type.agents': 'Agents', 'ui.audit.type.traffic': 'Traffic',
  'ui.audit.errors.one': '1 error', 'ui.audit.errors.many': '{0} errors', 'ui.audit.warnings.many': '{0} warnings', 'ui.audit.infos.many': '{0} infos'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
const agent = { apiName: 'Payments API', apiVersion: '1.0.0', criterion: 'described-fields', count: 6, places: [] };
const read: FindingSources = {
  audits: { overview: anAuditOverview(), failed: false },
  agents: { list: [agent], read: true, failed: false },
  divergences: { list: aDivergenceList(), followUps: aDivergenceFollowUps(), failed: false }
};
const counts = (sources: FindingSources) => waitingFindings(label, sources).types.map(type => `${type.name} ${type.count}`);

describe('the findings that wait for the team', () => {
  it('are those of the audit, of the agents and of the traffic, each type with its number', () => {
    const waiting = waitingFindings(label, read);
    expect(counts(read)).toEqual(['Security 1', 'Design 2', 'Agents 1', 'Traffic 3']);
    expect([waiting.total, waiting.audited, waiting.reading]).toEqual([7, true, 'complete']);
    expect(waiting.levels).toMatch(/^\d errors? · \d warnings/);
  });

  it('leave out a divergence the team ignores', () => {
    const [first, ...others] = aDivergenceFollowUps().followUps;
    const followUps = { ...aDivergenceFollowUps(), followUps: [{ ...first!, treatment: 'ignore' }, ...others] };
    expect(counts({ ...read, divergences: { ...read.divergences, followUps } })).toContain('Traffic 2');
  });

  it('are not all known while a part is read, nor when one failed', () => {
    const readings = [
      { ...read, audits: { overview: null, failed: false } },
      { ...read, agents: { list: [], read: false, failed: false } },
      { ...read, divergences: { list: null, followUps: null, failed: false } },
      { ...read, audits: { overview: null, failed: true } },
      { ...read, agents: { list: [], read: false, failed: true } },
      { ...read, divergences: { ...read.divergences, failed: true } }
    ].map(sources => waitingFindings(label, sources).reading);
    expect(readings).toEqual(['pending', 'pending', 'pending', 'partial', 'partial', 'partial']);
  });

  it('are none, before any audit, for a team without a contract', () => {
    const nothing = waitingFindings(label, {
      audits: { overview: anAuditOverview({ contracts: [], types: [] }), failed: false }, agents: { list: [], read: true, failed: false },
      divergences: { list: aDivergenceList({ apis: [] }), followUps: null, failed: false }
    });
    expect(nothing).toEqual({ reading: 'complete', audited: false, total: 0, levels: '', types: [] });
  });
});
