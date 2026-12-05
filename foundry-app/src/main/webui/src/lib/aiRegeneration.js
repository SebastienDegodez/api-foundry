// « Regenerate AI » (E1.7, 2nd sentence): the AI outputs are written once and
// regenerated only on request. A generation is sent again with the form field
// regenerateAi=true, so that Foundry asks the AI about every gap instead of
// taking again what it already wrote, and journals the call as a requested
// regeneration.
import { aiGenerated } from './review.js';

export const REGENERATE_AI = 'regenerateAi';

// A copy of the form of a generation that asks the AI again; the form given is
// left as it was, so that the same generation can be sent again.
export function withAiRegeneration(form) {
  const copy = new FormData();
  for (const [name, value] of form.entries()) {
    if (name !== REGENERATE_AI) {
      copy.append(name, value);
    }
  }
  copy.append(REGENERATE_AI, 'true');
  return copy;
}

// The regeneration of the proposal a generation created: the same form sent
// again to the same path, asking the AI again.
export function regeneration(proposalId, send, path, form) {
  return { proposalId, regenerate: () => send(path, withAiRegeneration(form)) };
}

// The regeneration the Review screen offers for this proposal: only for the
// proposal the generation created, while nothing of it is decided nor
// approved (a new proposal would replace it and leave those decisions behind),
// and only when one of its examples holds a value of the AI; none otherwise.
export function offeredRegeneration(known, proposal) {
  if (!known || !proposal || known.proposalId !== proposal.proposalId || proposal.approved) {
    return null;
  }
  const untouched = proposal.items.every(item => item.decision === 'pending');
  return untouched && proposal.items.some(aiGenerated) ? known.regenerate : null;
}
