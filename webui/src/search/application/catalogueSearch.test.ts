import { describe, expect, it } from 'vitest';
import type { CatalogueSearchResult } from '../../shared/kernel/foundry';
import { labelOf } from '../../shared/kernel/labels';
import { foundKind, foundText, moreText } from './catalogueSearch';

const labels = {
  'ui.search.result.api': '{0} · {1} · version {2}',
  'ui.search.result.operation': '{0} · {1}',
  'ui.search.result.field': '{0} dans {1} · {2}',
  'ui.search.kind.api': 'API',
  'ui.search.kind.operation': 'Opération',
  'ui.search.kind.field': 'Champ',
  'ui.search.kind.skill': 'Compétence',
  'ui.search.result.skill': '{0} · {1}',
  'ui.search.more': '{0} résultats sur {1} : précisez la recherche',
  'ui.catalogue.owner.common': 'Sans propriétaire',
  'ui.catalogue.owner.unknown': 'propriétaire inconnu'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
const api: CatalogueSearchResult = {
  kind: 'api', api: 'acme-payments', version: '2.1.0', owner: { kind: 'team', teams: ['payments-team'] }, operation: null, field: null
};

describe('catalogueSearch', () => {
  it('writes an API with its team and its version, an operation and a field with their API', () => {
    expect(foundText(label, api)).toBe('acme-payments · payments-team · version 2.1.0');
    expect(foundText(label, { ...api, kind: 'operation', operation: 'refunds.get' })).toBe('refunds.get · acme-payments');
    expect(foundText(label, { ...api, kind: 'skill', skill: 'Rembourser un paiement' })).toBe('Rembourser un paiement · acme-payments');
    expect(foundText(label, { ...api, kind: 'field', operation: 'refunds.get', field: 'refundId' })).toBe('refundId dans refunds.get · acme-payments');
  });

  it('names the owner of an API without one and of an API of no known team as the catalogue does', () => {
    expect(foundText(label, { ...api, owner: { kind: 'common', teams: [] } })).toBe('acme-payments · Sans propriétaire · version 2.1.0');
    expect(foundText(label, { ...api, owner: { kind: 'unknown', teams: [] } })).toBe('acme-payments · propriétaire inconnu · version 2.1.0');
  });

  it('names what each result is', () => {
    expect(['api', 'skill', 'operation', 'field'].map(kind => foundKind(label, { ...api, kind: kind as CatalogueSearchResult['kind'] })))
      .toEqual(['API', 'Compétence', 'Opération', 'Champ']);
  });

  it('asks to refine the search only when Foundry found more than it shows', () => {
    expect(moreText(label, 50, 60)).toBe('50 résultats sur 60 : précisez la recherche');
    expect(moreText(label, 50, 50)).toBeNull();
  });
});
