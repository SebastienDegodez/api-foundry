import type { ApiChange, Catalogue, CatalogueApi, CatalogueCounts, CatalogueOwner, CatalogueReliability, RecentChange, RecentDivergence } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { ageText, dayAndTime, groupedText, versionText } from '../../shared/kernel/written';
import { countText, ownerText, protocolText } from '../../shared/kernel/apiFacts';

// The catalogue of the portal (FR-101, FR-102) as pure functions: what Karim reads of each API Foundry listed. Every rule
// (which APIs, which version, who owns them) is Foundry's: the page only writes its answers.

// The date of the last verification in the person's time (NFR-03), « 2026-12-10 09:00 »; none before the first one.
export function verifiedOnText(verifiedAt: string | null): string | null {
  return dayAndTime(verifiedAt)?.join(' ') ?? null;
}

// The protocols whose APIs have a page of their operations (EP-001-S24).
const PROTOCOLS_WITH_OPERATIONS = ['REST', 'EVENT', 'GRAPHQL', 'GRPC'];

// What the card of an API opens: the page of its operations (FR-103), its « Changements » for a protocol without that page, or
// the proposed contract of an API without contract (EP-001-S15).
export type ApiEntry = 'operations' | 'changes' | 'proposed';

// The card of an API: what says which API it is, and whether a version proposed breaks. Every other fact is on its page and in « Qualité ».
export type CatalogueRow = {
  key: string;
  name: string;
  protocol: string;
  // The protocol as Foundry names it, in lower case, for its colour: « rest », « event », « graphql », « grpc ».
  protocolKey: string;
  owner: string;
  kind: CatalogueOwner['kind'];
  // « v2.3.0 », or « sans contrat » for an API seen only in the traffic.
  version: string;
  // What its contract says of it, as written and never interpreted; none when it says nothing (EP-001-S18).
  description: string | null;
  // « changement cassant » while a version proposed of it breaks a consumer (EP-001-S21); none otherwise.
  breaking: string | null;
  opens: ApiEntry;
};

// An API no team owns has a page whatever its protocol, where it is claimed (A4.2).
function entryOf(api: CatalogueApi): ApiEntry {
  if (api.proposedContract) {
    return 'proposed';
  }
  return api.owner.kind === 'common' || PROTOCOLS_WITH_OPERATIONS.includes(api.protocol) ? 'operations' : 'changes';
}

// One card per API, in the order Foundry listed them.
export function catalogueRows(label: Label, apis: CatalogueApi[]): CatalogueRow[] {
  return apis.map(api => ({
    key: `${api.name} ${api.version}`,
    name: api.name,
    protocol: protocolText(label, api.protocol),
    protocolKey: api.protocol.toLowerCase(),
    owner: ownerText(label, api.owner),
    kind: api.owner.kind,
    version: api.proposedContract ? label('ui.catalogue.withoutContract') : versionText(api.version),
    description: api.description || null,
    breaking: api.breaking ? label('ui.catalogue.breaking') : null,
    opens: entryOf(api)
  }));
}

// How long ago the catalogue was verified, as the portal writes every age (« 8 min », « 7 j 1 h »).
export { ageText };

// When the catalogue was last verified, as Foundry dated it (NFR-03): « vérifié il y a 8 min », or « ancienne · vérifié il
// y a 7 j 1 h » once Foundry finds it stale; nothing before the first verification.
export function verificationText(label: Label, catalogue: Pick<Catalogue, 'ageMinutes' | 'stale'>): string | null {
  if (catalogue.ageMinutes === null) {
    return null;
  }
  const verified = label('ui.catalogue.verified', ageText(label, catalogue.ageMinutes));
  return catalogue.stale ? label('ui.catalogue.stale', verified) : verified;
}

// With its verdict, « cassant » or « compatible », as diff.classifier v1 counted its breaking changes.
// With, under it, what the version proposed changes in one sentence (EP-001-S21); none when Foundry says nothing of it.
export type RecentChangeLine = { key: string; api: string; text: string; breaking: boolean; verdict: string; said: string | null };

// The « Changements récents » panel (FR-301, NFR-03): one line per comparison Foundry kept, in its order (the most recent
// first), « acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09 », its breaking changes always written, 0 included,
// as diff.classifier v1 counted them; the page counts nothing again.
// The change Foundry chose is written with the words of the « Changements » page (written), then « et 2 autres
// changements » when it found others (EP-001-S21, Q1).
export function recentChangeLines(label: Label, changes: RecentChange[], written: (change: ApiChange) => string): RecentChangeLine[] {
  // Two pull requests may propose the same version in one pass: the rank tells their lines apart.
  return changes.map((change, rank) => ({
    key: `${rank} ${change.api} ${change.proposedVersion}`,
    api: change.api,
    text: label('ui.catalogue.recent.line', change.api, versionText(change.currentVersion), versionText(change.proposedVersion),
      change.breaking, dayAndTime(change.comparedAt)?.[0] ?? ''),
    breaking: change.breaking > 0,
    verdict: label(change.breaking > 0 ? 'ui.catalogue.recent.breaking' : 'ui.catalogue.recent.compatible'),
    said: saidText(label, change, written)
  }));
}

function saidText(label: Label, change: RecentChange, written: (change: ApiChange) => string): string | null {
  if (!change.headline) {
    return null;
  }
  const said = written(change.headline);
  const others = change.otherChanges ?? 0;
  return others > 0 ? label(`ui.catalogue.recent.others.${others === 1 ? 'one' : 'many'}`, said, groupedText(others)) : said;
}

// A divergence line of the « Changements récents » panel (EP-001-S21, Q3): « acme-orders · GET /orders/{id} · status : une
// valeur hors de son enum · 2026-12-08 », dated by the day Foundry first saw it, each opening the « Changements » page of
// its API; in Foundry's order, the most recent first.
export type RecentDivergenceLine = { key: string; api: string; text: string; verdict: string };

export function recentDivergenceLines(label: Label, divergences: RecentDivergence[] | null | undefined): RecentDivergenceLine[] {
  return (divergences ?? []).map((divergence, rank) => ({
    key: `${rank} ${divergence.api} ${divergence.operation} ${divergence.rule} ${divergence.part} ${divergence.field}`,
    api: divergence.api,
    text: label('ui.catalogue.recent.divergence.line', divergence.api, divergence.operation,
      label(`ui.audit.rule.${divergence.rule}`, divergence.field || divergence.part), dayAndTime(divergence.seenAt)?.[0] ?? ''),
    verdict: label('ui.catalogue.recent.divergence')
  }));
}

// What the header of the catalogue counts, as Foundry counted it under the filters chosen (EP-001-S19, FR-101): « 24 API ·
// 6 équipes »; nothing from a Foundry that does not count.
export function countsText(label: Label, counts: CatalogueCounts | null | undefined): string | null {
  return counts
    ? label('ui.catalogue.counts', countText(label, 'ui.catalogue.count.apis', counts.apis), countText(label, 'ui.catalogue.count.teams', counts.teams))
    : null;
}

// A count of « Qualité »: what it counts and Foundry's count.
export type ReliabilityLine = { key: string; label: string; value: string };

// The counts of « Qualité » (EP-001-S20, FR-102, FR-104): « Contrats confrontés au trafic 21 / 24 », « Exemples
// rejoués dans Microcks 1 312 » (the thousands set apart by a narrow space), « API avec propriétaire 19 / 24 », as Foundry counted them over the whole catalogue; no
// line before the first pass. Foundry does not count the agents connected to its MCP server yet: no line for them.
export function reliabilityLines(label: Label, reliability: CatalogueReliability | null | undefined): ReliabilityLine[] | null {
  if (!reliability) {
    return null;
  }
  const share = (counted: { count: number; of: number }) => label('ui.catalogue.reliability.share', groupedText(counted.count), groupedText(counted.of));
  return [
    { key: 'trafficConfronted', label: label('ui.catalogue.reliability.trafficConfronted'), value: share(reliability.trafficConfronted) },
    { key: 'replayedExamples', label: label('ui.catalogue.reliability.replayedExamples'), value: groupedText(reliability.replayedExamples) },
    { key: 'owned', label: label('ui.catalogue.reliability.owned'), value: share(reliability.owned) }
  ];
}
