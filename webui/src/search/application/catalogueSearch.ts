// The results of the catalogue in the search of the top bar (EP-001-S05, FR-106) as pure functions: what the person reads
// of each API, skill of an agent, operation or field found, and of a search that found more than it shows. Foundry finds, ranks and counts;
// the page only writes what it answered in the person's language.
import type { CatalogueOwner, CatalogueSearchResult } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';

// The owner of an API as the catalogue names it: its teams, « Sans propriétaire » or « propriétaire inconnu ».
function ownerText(label: Label, owner: CatalogueOwner): string {
  if (owner.kind === 'unknown') {
    return label('ui.catalogue.owner.unknown');
  }
  return owner.kind === 'team' ? owner.teams.join(', ') : label('ui.catalogue.owner.common');
}

// A result as the person reads it: « acme-payments · payments-team · version 2.1.0 », « refunds.get · acme-payments »,
// « refundId dans refunds.get · acme-payments ».
export function foundText(label: Label, found: CatalogueSearchResult): string {
  switch (found.kind) {
    case 'skill':
      return label('ui.search.result.skill', found.skill, found.api);
    case 'operation':
      return label('ui.search.result.operation', found.operation, found.api);
    case 'field':
      return label('ui.search.result.field', found.field, found.operation, found.api);
    default:
      return label('ui.search.result.api', found.api, ownerText(label, found.owner), found.version);
  }
}

// What a result is: « API », « Compétence », « Opération » or « Champ ».
export function foundKind(label: Label, found: CatalogueSearchResult): string {
  return label(`ui.search.kind.${found.kind}`);
}

// « 50 résultats sur 60 : précisez la recherche » when Foundry found more results than it shows; none otherwise.
export function moreText(label: Label, shown: number, total: number): string | null {
  return total > shown ? label('ui.search.more', shown, total) : null;
}
