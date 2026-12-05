// Ported from foundry-app/src/main/webui/src/lib/aiRegeneration.js by scripts/migration/svelte2react.mjs
// « Regenerate AI » (E1.7, 2nd sentence): the AI outputs are written once and
// regenerated only on request. A generation is sent again asking the AI about
// every gap instead of taking again what it already wrote, and Foundry journals
// the call as a requested regeneration. The form field that says so is the HTTP
// adapter's (FoundryApi.generate).
import type { Proposal } from '../ports/FoundryApi';
import { aiGenerated } from './review';

// How to send again the generation that created a proposal.
export type Regeneration = { proposalId: string; regenerate: () => Promise<Proposal> };

// The regeneration of the proposal a generation created: the same generation
// sent again, asking the AI again. `send` sends the generation, with or without
// the request to ask the AI again.
export function regeneration(proposalId: string, send: (regenerateAi: boolean) => Promise<Proposal>): Regeneration {
  return { proposalId, regenerate: () => send(true) };
}

type Reviewed = {
  proposalId: string;
  approved?: boolean | undefined;
  items: { decision: string; values: { kind: string }[] }[];
};

// The regeneration the Review screen offers for this proposal: only for the
// proposal the generation created, while nothing of it is decided nor
// approved (a new proposal would replace it and leave those decisions behind),
// and only when one of its examples holds a value of the AI; none otherwise.
export function offeredRegeneration(known: Regeneration | null, proposal: Reviewed | null): (() => Promise<Proposal>) | null {
  if (!known || !proposal || known.proposalId !== proposal.proposalId || proposal.approved) {
    return null;
  }
  const untouched = proposal.items.every(item => item.decision === 'pending');
  return untouched && proposal.items.some(aiGenerated) ? known.regenerate : null;
}
