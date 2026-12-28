import type { ApiScore, AudienceStatus, CatalogueApi, CatalogueAudit, CatalogueDivergences, CatalogueExamples } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { countText } from '../../shared/kernel/apiFacts';
import { dayAndTime } from '../../shared/kernel/written';
// « Qualité », the APIs of the catalogue side by side (FR-102, FR-104), as pure functions: the short facts that compare them.
// The audit and the divergences are dated on the page of its API, which the row opens. Every count is Foundry's.

const OPENAPI_PROTOCOL = 'REST';

export type QualityRow = {
  key: string;
  name: string;
  // The status of its contract for each audience, « Agent-native · 93 % »; none for an API without points.
  agents: string | null;
  humans: string | null;
  // None for an API whose contract is no OpenAPI one: neither its traffic nor its audit is read (EP-001-S16, Q1).
  divergences: string | null;
  audit: string | null;
  examples: string;
};

export type ScoreAudience = 'agents' | 'humans';
export type QualityOrder = 'name' | ScoreAudience;

// « Agent-native, à confirmer · 83 % » while the status is only kept for a while.
function statusText(label: Label, { status, percent, keptUntil }: AudienceStatus): string {
  const name = label(`ui.score.status.${status}`);
  return label('ui.score.status', keptUntil ? label('ui.score.status.toConfirm', name) : name, percent);
}

// « 4, dont 1 accepté »; « pas de trafic observé », never « 0 », when no traffic was observed.
function divergencesCount(label: Label, divergences: CatalogueDivergences | null | undefined): string {
  if (!divergences || divergences.ageMinutes === null || divergences.breaking === null || divergences.nonBreaking === null) {
    return label('ui.catalogue.divergences.notObserved');
  }
  const found = String(divergences.breaking + divergences.nonBreaking);
  const accepted = divergences.accepted ?? 0;
  return accepted > 0 ? countText(label, 'ui.catalogue.divergences.accepted', accepted, found) : found;
}

// « 2 erreurs », « 1 erreur, dernier audit en échec » once a later one failed, « audit en échec » when none succeeded.
function auditCount(label: Label, audit: CatalogueAudit | null | undefined): string {
  const failed = dayAndTime(audit?.failedAt) !== null;
  if (!dayAndTime(audit?.auditedAt)) {
    return label(failed ? 'ui.quality.audit.failed' : 'ui.catalogue.audit.notYet');
  }
  const errors = countText(label, 'ui.catalogue.audit.errors', audit?.errors ?? 0);
  return failed ? label('ui.quality.audit.lastFailed', errors) : errors;
}

// « 3 vérifiés » once some passed their last test in Microcks, else « 5 relus »: nothing unverified is written « vérifié » (EP-001-S13).
function examplesCount(label: Label, examples: CatalogueExamples | null | undefined): string {
  const verified = examples?.verified ?? 0;
  return verified > 0
    ? countText(label, 'ui.quality.examples.verified', verified)
    : countText(label, 'ui.quality.examples.reviewed', examples?.reviewed ?? 0);
}

// The best share first, the APIs without points last, in Foundry's order between equals; the share compares them, as the
// points possible differ from a contract to another.
function inOrder(apis: CatalogueApi[], scoreOf: Map<string, ApiScore>, order: QualityOrder): CatalogueApi[] {
  if (order === 'name') {
    return apis;
  }
  const share = (api: CatalogueApi) => scoreOf.get(api.name)?.[order].percent ?? -1;
  return [...apis].sort((one, other) => share(other) - share(one));
}

// One row per API a team owns and whose contract is in force: of an API without owner only four facts are read (A4.2), and a
// proposed contract is not verified yet (EP-001-S15).
export function qualityRows(label: Label, apis: CatalogueApi[], scores: ApiScore[], order: QualityOrder): QualityRow[] {
  const scoreOf = new Map(scores.map(score => [score.api, score]));
  const compared = apis.filter(api => api.owner.kind !== 'common' && !api.proposedContract);
  return inOrder(compared, scoreOf, order).map(api => {
    const score = scoreOf.get(api.name);
    const openApi = api.protocol === OPENAPI_PROTOCOL;
    return {
      key: `${api.name} ${api.version}`,
      name: api.name,
      agents: score ? statusText(label, score.agents) : null,
      humans: score ? statusText(label, score.humans) : null,
      divergences: openApi ? divergencesCount(label, api.divergences) : null,
      audit: openApi ? auditCount(label, api.audit) : null,
      examples: examplesCount(label, api.examples)
    };
  });
}
