import { describe, expect, it, vi } from 'vitest';
import { REGENERATE_AI, offeredRegeneration, regeneration, withAiRegeneration } from './aiRegeneration.js';

const AI = { decision: 'pending', values: [{ path: 'request.body.price', kind: 'ai' }] };
const CONTRACT = { decision: 'pending', values: [{ path: 'request.body.name', kind: 'contract' }] };

function form(entries) {
  const built = new FormData();
  entries.forEach(([name, value]) => built.append(name, value));
  return built;
}

describe('aiRegeneration', () => {
  it('asks the AI again with the same fields, the form given left as it was', () => {
    const generation = form([['name', 'Claims API'], ['version', '0.9'], ['technique', 'nominal'],
      ['technique', 'declared-error']]);

    const again = withAiRegeneration(generation);

    expect([...again.entries()]).toEqual([['name', 'Claims API'], ['version', '0.9'], ['technique', 'nominal'],
      ['technique', 'declared-error'], [REGENERATE_AI, 'true']]);
    expect(generation.has(REGENERATE_AI)).toBe(false);
  });

  it('asks it once, whatever the form already said', () => {
    const again = withAiRegeneration(form([['name', 'Claims API'], [REGENERATE_AI, 'false']]));

    expect(again.getAll(REGENERATE_AI)).toEqual(['true']);
  });

  it('sends the same generation again to the same path', async () => {
    const send = vi.fn().mockResolvedValue({ proposalId: 'p2' });
    const known = regeneration('p1', send, '/api/proposals/microcks', form([['name', 'Claims API']]));

    expect(known.proposalId).toBe('p1');
    expect(await known.regenerate()).toEqual({ proposalId: 'p2' });
    expect(send.mock.calls[0][0]).toBe('/api/proposals/microcks');
    expect([...send.mock.calls[0][1].entries()]).toEqual([['name', 'Claims API'], [REGENERATE_AI, 'true']]);
  });

  it('offers it only for the proposal the generation created, holding an AI value', () => {
    const regenerate = () => {};
    const known = { proposalId: 'p1', regenerate };

    expect(offeredRegeneration(known, { proposalId: 'p1', items: [CONTRACT, AI] })).toBe(regenerate);
    expect(offeredRegeneration(known, { proposalId: 'p1', items: [CONTRACT] })).toBeNull();
    expect(offeredRegeneration(known, { proposalId: 'p9', items: [AI] })).toBeNull();
    expect(offeredRegeneration(null, { proposalId: 'p1', items: [AI] })).toBeNull();
    expect(offeredRegeneration(known, null)).toBeNull();
  });

  it('offers none once an example is decided or the proposal approved', () => {
    const known = { proposalId: 'p1', regenerate: () => {} };

    expect(offeredRegeneration(known, { proposalId: 'p1', items: [{ ...CONTRACT, decision: 'accepted' }, AI] }))
      .toBeNull();
    expect(offeredRegeneration(known, { proposalId: 'p1', approved: true, items: [AI] })).toBeNull();
  });
});
