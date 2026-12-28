import { describe, expect, it } from 'vitest';
import type { AgentCard, ApiAgentCard } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { faultLines, originText, readAgentCard, schemeText } from './agentCard';

const label: Label = (key, ...parameters) => [key, ...parameters].join(' ');
const card: AgentCard = { name: 'Agent sinistres', description: 'd', version: '1.0.0', skills: [], addresses: [], authentication: [], changedAt: '2026-12-20T12:00:00Z' };
const agent = (changes: Partial<ApiAgentCard> = {}): ApiAgentCard => ({ owner: { kind: 'team', teams: ['sinistres-team'] }, card, refused: null, ...changes });
const refused = { file: 'agent-card.json', faults: [{ place: 'skills', expected: 'filledList' as const }, { place: '', expected: 'shorterFile' as const }] };

describe('agentCard', () => {
  it('is none for an API without agent, unless its team has a card to correct', async () => {
    const reading = (read: ApiAgentCard) => readAgentCard(fakeFoundryApi({ apiAgentCard: async () => read }), 'claims');
    expect(await reading(agent())).toEqual(agent());
    expect(await reading(agent({ card: null }))).toBeNull();
    expect(await reading(agent({ card: null, refused }))).not.toBeNull();
  });

  it('says who declared the agent, and when its card last changed if the forge told it', () => {
    expect(originText(label, agent())).toBe('ui.agent.origin sinistres-team ui.agent.changed 2026-12-20');
    expect(originText(label, agent({ card: { ...card, changedAt: null } }))).toBe('ui.agent.origin sinistres-team');
    expect(originText(label, agent({ card: null }))).toBe('ui.agent.origin sinistres-team');
  });

  it('says how to prove who one is, with what the card tells of it', () => {
    expect(schemeText(label, { name: 'a', kind: 'http', detail: 'Bearer' })).toBe('ui.agent.scheme.detailed ui.agent.scheme.http Bearer');
    expect(schemeText(label, { name: 'a', kind: 'mutualTls', detail: null })).toBe('ui.agent.scheme.mutualTls');
  });

  it('tells each place to correct, the whole file by its name', () => {
    expect(faultLines(label, refused)).toEqual(['ui.agent.expected.filledList skills', 'ui.agent.expected.shorterFile ui.agent.wholeFile']);
  });
});
