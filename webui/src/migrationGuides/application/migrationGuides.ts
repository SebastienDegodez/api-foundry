// The migration guides of an API (FR-304, FR-410, NFR-02) as use cases and pure functions. Foundry proposes each guide,
// deterministic, from the diff and the verified examples only; the owner team accepts it with its explanation corrected,
// or rejects it. The page only writes what Foundry answers: it never writes a call nor decides what is published.
import { changeText, versionsText } from '../../shared/kernel/changes';
import { isOfAChannel } from '../../shared/kernel/eventChanges';
import { isOfGraphQl } from '../../shared/kernel/graphQlChanges';
import { isOfGrpc } from '../../shared/kernel/grpcChanges';
import type { MigrationGuide, MigrationGuidesReview } from '../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import { dayAndTime, versionText } from '../../shared/kernel/written';
import type { MigrationGuidesGateway } from './MigrationGuidesGateway';

// The guides the section shows: the review of the owner team the person belongs to; anyone else reads each guide
// published under its change, on the « Changements » page itself (EP-003-S09).
export type MigrationGuidesPage = { team: string | null; guides: MigrationGuide[] };

export type GuideCode = { title: string; code: string };
export type GuideCard = {
  id: string;
  operation: string;
  path: string | null;
  versions: string;
  change: string;
  verdict: string;
  // « proposé par Foundry, rédigé sans IA »: no AI wrote it (Q1).
  origin: string;
  // The verified example its calls are drawn from, or « aucun exemple vérifié pour illustrer ce changement » (Q3).
  example: string;
  before: GuideCode | null;
  after: GuideCode | null;
  // « cette opération n'existe plus dans v3.0.0 », when no call comes after.
  removed: string | null;
  state: MigrationGuide['state'];
  // The explanation the owner team starts from, before it corrects it.
  proposedExplanation: string;
  explanation: string | null;
  // « relu par payments-team le 2026-12-10 », « rejeté par payments-team le 2026-12-10 ».
  reviewed: string | null;
  // « publié », « guide de migration non publié ».
  publication: string | null;
};

// The review of the person's owner team; none to anyone else, who reads the guides published under their change.
export function readMigrationGuides(gateway: MigrationGuidesGateway, name: string): Promise<MigrationGuidesPage> {
  return gateway.migrationGuideReview(name);
}

// Accepts a guide with its explanation as corrected, trimmed: Foundry publishes it, reviewed by the team on that day.
export function acceptMigrationGuide(gateway: MigrationGuidesGateway, name: string, guide: string, explanation: string): Promise<MigrationGuidesReview> {
  return gateway.acceptMigrationGuide(name, guide, explanation.trim());
}

// Rejects a guide: nothing is published.
export function rejectMigrationGuide(gateway: MigrationGuidesGateway, name: string, guide: string): Promise<MigrationGuidesReview> {
  return gateway.rejectMigrationGuide(name, guide);
}

// Whether an explanation can be accepted: between 1 and 4000 characters once trimmed, as Foundry keeps it.
export function acceptable(explanation: string): boolean {
  const length = explanation.trim().length;
  return length > 0 && length <= 4000;
}

// Where the words of a guide without a call are: Foundry writes none for an Events API nor for a GraphQL one nor for a gRPC service; a REST API has its own.
function wordsOf(guide: MigrationGuide): 'event.' | 'graphql.' | 'grpc.' | '' {
  if (isOfGraphQl(guide.key)) {
    return 'graphql.';
  }
  if (isOfGrpc(guide.key)) {
    return 'grpc.';
  }
  return isOfAChannel(guide.change) ? 'event.' : '';
}

// « Rien n'est publié sans l'accord de payments-team. », and that Foundry writes no code where it writes none.
export const introText = (labels: Labels, { guides, team }: MigrationGuidesPage) =>
  labelOf(labels, `ui.migrationGuides.${guides.map(wordsOf).find(words => words !== '') ?? ''}intro`, team);

function reviewedText(labels: Labels, guide: MigrationGuide): string | null {
  const day = dayAndTime(guide.reviewedAt)?.[0] ?? '';
  if (guide.state === 'proposed' || guide.reviewedBy === null) {
    return null;
  }
  return labelOf(labels, guide.state === 'accepted' ? 'ui.migrationGuides.reviewed' : 'ui.migrationGuides.rejected', guide.reviewedBy, day);
}

function publicationText(labels: Labels, guide: MigrationGuide): string | null {
  if (guide.state === 'proposed') {
    return null;
  }
  return labelOf(labels, guide.state === 'accepted' ? 'ui.migrationGuides.published' : 'ui.migrationGuides.unpublished');
}

// Each guide in Foundry's order, the most recent comparison first: its operation, its change and the verdict of
// diff.classifier v1, its calls before and after as Foundry wrote them, and its review.
export function guideCards(labels: Labels, guides: MigrationGuide[]): GuideCard[] {
  return guides.map(guide => {
    const change = changeText(labels, guide.change);
    const current = versionText(guide.currentVersion);
    const proposed = versionText(guide.proposedVersion);
    const calls = guide.calls;
    const words = wordsOf(guide);
    return {
      id: guide.id,
      operation: guide.operation,
      path: words !== '' || guide.operation === guide.key ? null : guide.key,
      versions: versionsText(labels, guide),
      change,
      verdict: labelOf(labels, `ui.changes.verdict.${guide.change.verdict}`),
      origin: labelOf(labels, 'ui.migrationGuides.deterministic'),
      example: calls ? labelOf(labels, 'ui.migrationGuides.example', calls.example) : labelOf(labels, words === '' ? 'ui.migrationGuides.noExample' : `ui.migrationGuides.${words}example`),
      before: calls && { title: labelOf(labels, 'ui.migrationGuides.before', current), code: calls.before },
      after: calls?.after ? { title: labelOf(labels, 'ui.migrationGuides.after', proposed), code: calls.after } : null,
      removed: calls && calls.after === null ? labelOf(labels, 'ui.migrationGuides.removed', proposed) : null,
      state: guide.state,
      proposedExplanation: labelOf(labels, `ui.migrationGuides.${words}proposedExplanation`, change, guide.operation, proposed),
      explanation: guide.explanation,
      reviewed: reviewedText(labels, guide),
      publication: publicationText(labels, guide)
    };
  });
}
