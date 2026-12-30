// The facts of an API of the catalogue as pure functions (FR-101, FR-102, NFR-03): its owner, its protocol, the dated
// summary of its last audit and its contract / traffic divergences, written in the person's language. The catalogue and
// the page of an API both write them, so they belong to the shared kernel; every fact is Foundry's.
import type { ApiPage, CatalogueAudit, CatalogueDivergences, CatalogueOwner } from './foundry';
import type { Label } from './labels';
import { ageText, dayAndTime } from './written';

// The owner as people read it: its teams, « Sans propriétaire », or « propriétaire inconnu », never « Sans propriétaire » when unknown.
export function ownerText(label: Label, owner: CatalogueOwner): string {
  if (owner.kind === 'unknown') {
    return label('ui.catalogue.owner.unknown');
  }
  return owner.kind === 'team' ? owner.teams.join(', ') : label('ui.catalogue.owner.common');
}

// When Microcks imported the API, in the person's time: « importée le 2026-12-09 à 10:12 »; unknown without a date.
export function importText(label: Label, importedAt: string | null | undefined): string {
  const imported = dayAndTime(importedAt);
  return imported ? label('ui.catalogue.imported', ...imported) : label('ui.catalogue.importedUnknown');
}

// A count of the audit as the message files write it: zero, one or many (« 0 erreur » in French, « 0 errors » in English).
const COUNT_FORMS: Record<number, string> = { 0: 'zero', 1: 'one' };

export function countText(label: Label, key: string, count: number, ...before: unknown[]): string {
  return label(`${key}.${COUNT_FORMS[count] ?? 'many'}`, ...before, count);
}

// The dated summary of the last audit of an API as Foundry kept it (EP-001-S03, FR-102, NFR-03): « audit : 2 erreurs,
// 5 avertissements · audité le 2026-12-09 à 10:20 », followed by « · dernier audit en échec le … » after a failure;
// « audit en échec le … » when no audit succeeded; « pas encore audité » otherwise. A dated fact, never its detail.
export function auditText(label: Label, audit: CatalogueAudit | null | undefined): string {
  const audited = dayAndTime(audit?.auditedAt);
  const failed = dayAndTime(audit?.failedAt);
  const summary = audited && audit
    ? label('ui.catalogue.audit.summary', countText(label, 'ui.catalogue.audit.errors', audit.errors ?? 0),
      countText(label, 'ui.catalogue.audit.warnings', audit.warnings ?? 0), ...audited)
    : null;
  if (summary) {
    return failed ? label('ui.catalogue.audit.lastFailed', summary, ...failed) : summary;
  }
  return failed ? label('ui.catalogue.audit.failed', ...failed) : label('ui.catalogue.audit.notYet');
}

// The contract / traffic divergences of an API as Foundry counted them (EP-001-S10, FR-102, NFR-02, NFR-03): « 0 écart
// contrat / trafic · vérifié il y a 2 h », « 1 écart cassant · 3 non cassants, dont 1 accepté · vérifié il y a 40 min »
// (the accepted ones only once there is one), or « pas de trafic observé », never « 0 écart », when no traffic was
// observed. A dated fact, never a verdict nor a value of the traffic; the page counts nothing again.
export function divergencesText(label: Label, divergences: CatalogueDivergences | null | undefined): string {
  if (!divergences || divergences.ageMinutes === null || divergences.breaking === null || divergences.nonBreaking === null) {
    return label('ui.catalogue.divergences.notObserved');
  }
  const { breaking, nonBreaking } = divergences;
  const accepted = divergences.accepted ?? 0;
  const counts = breaking + nonBreaking === 0
    ? label('ui.catalogue.divergences.none')
    : label('ui.catalogue.divergences.counts', countText(label, 'ui.catalogue.divergences.breaking', breaking),
      countText(label, 'ui.catalogue.divergences.nonBreaking', nonBreaking));
  const found = accepted > 0 ? countText(label, 'ui.catalogue.divergences.accepted', accepted, counts) : counts;
  return label('ui.catalogue.divergences.checked', found, label('ui.catalogue.verified', ageText(label, divergences.ageMinutes)));
}

// The label of a protocol on the page (FR-101): « REST », « Événements », « GraphQL ».
export function protocolText(label: Label, protocol: string): string {
  return label(`ui.catalogue.protocol.${protocol}`);
}

// Whether Foundry audits the API and confronts it with the traffic: it reads the OpenAPI contracts alone for both, so an API of
// another protocol has a dash there, never « pas encore audité » nor « pas de trafic observé ». Without a protocol, it is REST.
export function hasOpenApiContract(protocol: string | undefined): boolean {
  return (protocol ?? 'REST') === 'REST';
}

// The operation a command shows as example (EP-004-S04 AC-05, FR-501): one the API names by an operationId (the only names
// the command line takes), the one with the most reviewed examples, the first of the page on a tie or when the page gives no
// examples; none when no operation of the API has an operationId.
export function exampleOperation(page: ApiPage | null): string | null {
  const reviewed = (name: string) => page?.examples?.find(examples => examples.operation === name)?.examples.reviewed.length ?? 0;
  return namedOperations(page).reduce<string | null>((best, operation) =>
    best === null || reviewed(operation) > reviewed(best) ? operation : best, null);
}

// The operations of the API the command line takes: those its contract names by an operationId, in the order of the page.
export function namedOperations(page: ApiPage | null): string[] {
  return (page?.operations ?? []).filter(operation => operation.operation !== operation.key).map(operation => operation.operation);
}
