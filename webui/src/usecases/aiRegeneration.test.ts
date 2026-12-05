// Ported from foundry-app/src/main/webui/src/lib/aiRegeneration.test.js by scripts/migration/svelte2react.mjs.
// The form cases (« asks the AI again with the same fields, the form given left as it was », « asks it once, whatever
// the form already said ») and the path case (« to the same path ») moved to adapters/httpFoundryApi.test.ts: the
// form and the paths are the adapter's.
import { describe, expect, it, vi } from 'vitest';
import { offeredRegeneration, regeneration } from './aiRegeneration';

const AI = { decision: 'pending', values: [{ path: 'request.body.price', kind: 'ai' }] };
const CONTRACT = { decision: 'pending', values: [{ path: 'request.body.name', kind: 'contract' }] };
const created = (proposalId: string) => ({ proposalId, items: [] });

describe('aiRegeneration', () => {
  it('sends the same generation again, asking the AI again', async () => {
    const send = vi.fn().mockResolvedValue(created('p2'));
    const known = regeneration('p1', send);

    expect(known.proposalId).toBe('p1');
    expect(await known.regenerate()).toEqual(created('p2'));
    expect(send).toHaveBeenCalledExactlyOnceWith(true);
  });

  it('offers it only for the proposal the generation created, holding an AI value', () => {
    const known = regeneration('p1', async () => created('p2'));

    expect(offeredRegeneration(known, { proposalId: 'p1', items: [CONTRACT, AI] })).toBe(known.regenerate);
    expect(offeredRegeneration(known, { proposalId: 'p1', items: [CONTRACT] })).toBeNull();
    expect(offeredRegeneration(known, { proposalId: 'p9', items: [AI] })).toBeNull();
    expect(offeredRegeneration(null, { proposalId: 'p1', items: [AI] })).toBeNull();
    expect(offeredRegeneration(known, null)).toBeNull();
  });

  it('offers none once an example is decided or the proposal approved', () => {
    const known = regeneration('p1', async () => created('p2'));

    expect(offeredRegeneration(known, { proposalId: 'p1', items: [{ ...CONTRACT, decision: 'accepted' }, AI] }))
      .toBeNull();
    expect(offeredRegeneration(known, { proposalId: 'p1', approved: true, items: [AI] })).toBeNull();
  });
});
