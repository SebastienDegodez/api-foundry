// Ported from foundry-app/src/main/webui/src/lib/ownership.js by scripts/migration/svelte2react.mjs
import type { Label } from './labels';
// The API ownership rule as the lists show it (§11 Isolation): every team sees
// every API; an API belongs to the team bound to the repository of its Microcks
// importer, and only that team changes it; an API with no owner is common and
// every team may change it, with a warning. Microcks labels only filter. The
// page writes what Foundry returns (owners, common, changeable): it never
// decides ownership itself.

export const MINE = 'mine';
export const COMMON = 'common';
export const ALL = 'all';
const LABEL = 'label:';

// An API of a list: one Microcks imported, or a traffic candidate (apiName, apiVersion), which says only whether the
// team may change it.
export type Ownable = {
  name?: string;
  version?: string;
  apiName?: string;
  apiVersion?: string;
  owners?: string[];
  common?: boolean;
  changeable?: boolean;
  labels?: string[];
};

// The filters a list offers, « My APIs » first (the default: those the team may
// change, its own and the common ones, so that a common API is never hidden),
// then the common APIs alone, every API, and one per Microcks label.
export function filters(label: Label, apis: Ownable[]) {
  const labels = [...new Set(apis.flatMap(api => api.labels ?? []))].sort();
  return [
    { value: MINE, text: label('ui.ownership.mine') },
    { value: COMMON, text: label('ui.ownership.common') },
    { value: ALL, text: label('ui.ownership.all') },
    ...labels.map(name => ({ value: `${LABEL}${name}`, text: label('ui.ownership.label', name) }))
  ];
}

// The APIs a filter keeps: « mine » those the team may change (its own and the
// common ones), « common » those no team owns, a label those that carry it.
export function filtered<T extends Ownable>(apis: T[], filter: string | undefined): T[] {
  if (filter === ALL) {
    return apis;
  }
  if (filter === COMMON) {
    return apis.filter(api => api.common);
  }
  if (filter?.startsWith(LABEL)) {
    const name = filter.slice(LABEL.length);
    return apis.filter(api => (api.labels ?? []).includes(name));
  }
  return apis.filter(api => api.changeable);
}

// What a list writes beside an API: nothing for the team's own, a warning chip
// for a common one, « belongs to X » (actions disabled) for another team's,
// « owner unknown » (actions disabled) when its importer lost its link to it:
// Foundry then answers no owner team and not common.
export type Ownership = { kind: 'unknown' | 'common' | 'other' | 'own'; chip: string; title: string };

export function ownership(label: Label, api: Ownable): Ownership {
  const name = `${api.apiName ?? api.name} ${api.apiVersion ?? api.version}`;
  if (!api.common && (api.owners ?? []).length === 0) {
    return { kind: 'unknown', chip: label('ui.ownership.unknownChip'),
      title: label('ui.ownership.unknownWarning', name) };
  }
  if (api.common) {
    return { kind: 'common', chip: label('ui.ownership.commonChip'), title: label('ui.ownership.commonWarning', name) };
  }
  if (!api.changeable) {
    const owners = (api.owners ?? []).join(', ');
    return { kind: 'other', chip: label('ui.ownership.belongsTo', owners),
      title: label('ui.ownership.belongsToOf', name, owners) };
  }
  return { kind: 'own', chip: '', title: '' };
}
