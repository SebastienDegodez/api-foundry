import type { LastApiClaim } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { dayAndTime } from '../../shared/kernel/written';
// How a team reads its last claim on an API (A4.9), as a pure function: what became of it, and who asked while it waits. An owner the API
// received otherwise is told from the side of the team that received it, or of the others.

export type ClaimText = { state: string; detail: string | null };

export function claimText(label: Label, api: string, { outcome, person, at }: LastApiClaim): ClaimText {
  switch (outcome) {
    case 'waiting': return { state: label('ui.claim.waiting'), detail: label('ui.claim.waiting.by', person, dayAndTime(at)?.[0] ?? at) };
    case 'refused': return { state: label('ui.claim.refused', person), detail: null };
    case 'validated': return { state: label('ui.claim.validated', person), detail: null };
    case 'closedAsYours': return { state: label('ui.claim.closed.yours', api), detail: null };
    case 'closedElsewhere': return { state: label('ui.claim.closed.elsewhere', api), detail: null };
  }
}
