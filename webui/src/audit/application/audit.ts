// What the Quality screen shows (PRD §19, Audit des contrats; E1.9), read from the HTTP resources: the page writes the
// findings Foundry returns, it never judges a contract itself. The paths of the resources are the HTTP adapter's.
import type { AuditFinding, AuditPlace, AuditOverview, AuditSummary, CorrectionPreview } from '../../shared/kernel/foundry';
import type { Label, Labels } from '../../shared/kernel/labels';
import type { FoundContract, Tally, TallyOfType } from './otherFindings';

// The figure of the Audit tab: every finding of the last audits.
export function auditCount(overview: { contracts: Pick<AuditSummary, 'errors' | 'warnings'>[] } | null | undefined): number {
  return (overview?.contracts ?? []).reduce((sum, contract) => sum + contract.errors + contract.warnings, 0);
}

// Zone 2: where a contract was read and the part Foundry gives its source among the sources of its API (E2.4):
// « Microcks · primary », « git · primary », « Microcks · secondary », « git · no Microcks copy »; a file the CLI was
// given plays no part and is named by its path.
export function sourceText(label: Label, contract: Pick<AuditSummary, 'source' | 'role'> & { artifact?: string }): string {
  const kind = label(`ui.audit.source.kind.${contract.source}`);
  return contract.role ? `${kind} · ${label(`ui.audit.role.${contract.role}`)}` : `${kind} · ${contract.artifact}`;
}

// Zone 2: the file a contract was read from, for its tooltip: none for Microcks.
export function sourceFile(contract: Pick<AuditSummary, 'source' | 'artifact'>): string {
  return contract.source === 'microcks' ? '' : contract.artifact;
}

// « 1 error », « 3 findings »: a number with its word.
function counted(label: Label, key: string, count: number): string {
  return count === 1 ? label(`${key}.one`) : label(`${key}.many`, count);
}

export type LevelCount = { kind: 'error' | 'warning' | 'info'; text: string };

// How many findings of each level, the errors first, each in words; a level that has none is not written.
export function levels(label: Label, tally: Tally): LevelCount[] {
  const infos = tally.infos ?? 0;
  return [
    ...(tally.errors > 0 ? [{ kind: 'error', text: counted(label, 'ui.audit.errors', tally.errors) } as const] : []),
    ...(tally.warnings > 0 ? [{ kind: 'warning', text: counted(label, 'ui.audit.warnings', tally.warnings) } as const] : []),
    ...(infos > 0 ? [{ kind: 'info', text: counted(label, 'ui.audit.infos', infos) } as const] : [])
  ];
}

// The type a person follows findings by, which Foundry gives with each of them. Null is every type.
export type TypeFilter = string | null;

export const typeName = (label: Label, type: string): string => label(`ui.audit.type.${type}`);

const sizeOf = (tally: Tally): number => tally.errors + tally.warnings + (tally.infos ?? 0);

export type TypeChoice = { type: TypeFilter; text: string };

// The filter: every type at once, then each type that has findings, its number in its name.
export function typeChoices(label: Label, types: TallyOfType[]): TypeChoice[] {
  const all = types.reduce((sum, tally) => sum + sizeOf(tally), 0);
  return [
    { type: null, text: label('ui.audit.type.count', label('ui.audit.type.all'), all) },
    ...types.map(tally => ({ type: tally.type, text: label('ui.audit.type.count', typeName(label, tally.type), sizeOf(tally)) }))
  ];
}

// The filter still chosen: a type whose last finding is gone leaves every type shown.
export function filterKept(types: TallyOfType[], type: TypeFilter): TypeFilter {
  return types.some(tally => tally.type === type) ? type : null;
}

// The findings of a contract the filter counts.
export function tallyOf(contract: Tally & Pick<FoundContract, 'types'>, type: TypeFilter): Tally {
  return type === null ? contract : contract.types.find(tally => tally.type === type) ?? { errors: 0, warnings: 0 };
}

// The contracts the filter keeps: every one of them, or those with a finding of the type.
export function contractsOf<Contract extends Pick<FoundContract, 'types'>>(contracts: Contract[], type: TypeFilter): Contract[] {
  return type === null ? contracts : contracts.filter(contract => contract.types.some(tally => tally.type === type));
}

// « 2 APIs, 4 findings »: what the filter leaves, said again each time it changes.
export function shownText(label: Label, contracts: (Tally & Pick<FoundContract, 'types'>)[], type: TypeFilter): string {
  const findings = contracts.reduce((sum, contract) => sum + sizeOf(tallyOf(contract, type)), 0);
  return label('ui.audit.shown', counted(label, 'ui.audit.contracts', contracts.length), counted(label, 'ui.audit.found', findings));
}

// « Security 2 · Design 1 »: the types of a contract the filter leaves.
export function typesText(label: Label, contract: Pick<FoundContract, 'types'>, type: TypeFilter): string {
  return contract.types
    .filter(tally => type === null || tally.type === type)
    .map(tally => label('ui.audit.type.count', typeName(label, tally.type), sizeOf(tally)))
    .join(' · ');
}

// Whether the name and the version leave a doubt: the same API audited in Microcks and in git.
export function isAuditedTwice(contracts: Pick<AuditSummary, 'apiName' | 'apiVersion'>[], contract: Pick<AuditSummary, 'apiName' | 'apiVersion'>): boolean {
  return contracts.filter(other => other.apiName === contract.apiName && other.apiVersion === contract.apiVersion).length > 1;
}

type Levelled = { type: string; level: string };

export type FindingGroup<Finding> = { type: string; findings: Finding[] };

// The findings of a contract under their type, in the order Foundry gives the types, the errors of each first.
export function groupsOf<Finding extends Levelled>(findings: Finding[], types: TallyOfType[], type: TypeFilter): FindingGroup<Finding>[] {
  return types
    .filter(tally => type === null || tally.type === type)
    .map(tally => ({ type: tally.type, findings: errorsFirst(findings.filter(finding => finding.type === tally.type)) }))
    .filter(group => group.findings.length > 0);
}

const LEVELS = ['error', 'warning', 'info'];

function errorsFirst<Finding extends Levelled>(findings: Finding[]): Finding[] {
  return LEVELS.flatMap(level => findings.filter(finding => finding.level === level));
}

function sameDay(one: Date, other: Date): boolean {
  return one.getFullYear() === other.getFullYear() && one.getMonth() === other.getMonth() && one.getDate() === other.getDate();
}

// Zone 2: « today 14:02 », « yesterday », or the date of an older audit, in the person's own time zone.
export function lastAudit(label: Label, auditedAt: string, now: Date = new Date()): string {
  const at = new Date(auditedAt);
  const yesterday = new Date(now);
  yesterday.setDate(now.getDate() - 1);
  if (sameDay(at, now)) {
    const time = `${String(at.getHours()).padStart(2, '0')}:${String(at.getMinutes()).padStart(2, '0')}`;
    return label('ui.audit.today', time);
  }
  if (sameDay(at, yesterday)) {
    return label('ui.audit.yesterday');
  }
  return at.toISOString().slice(0, 10);
}

// Zone 3: the place of a finding, its operation (« POST /orders ») or component, or how many when there are several
// (« 3 operations »).
export function where(label: Label, finding: { places: Pick<AuditPlace, 'site' | 'kind'>[] }): { text: string; code: boolean } {
  const places = finding.places;
  if (places.length === 1) {
    return { text: places[0]?.site ?? '', code: true };
  }
  const key = places.every(place => place.kind === 'operation') ? 'ui.audit.where.operations' : 'ui.audit.where.places';
  return { text: label(key, places.length), code: false };
}

export type MessagePart = { text: string; code: boolean };

// Zone 3: the rule's message, its arguments as code (« Inconsistent naming orderId / order_id »), in parts the page
// writes one by one.
export function messageParts(labels: Labels, finding: Pick<AuditFinding, 'rule' | 'arguments'>): MessagePart[] {
  const pattern = labels[`ui.audit.rule.${finding.rule}`] ?? finding.rule;
  return pattern
    .split(/(\{\d+\})/)
    .filter(part => part !== '')
    .flatMap((part): MessagePart[] => {
      const argument = /^\{(\d+)\}$/.exec(part);
      if (!argument) {
        return [{ text: part, code: false }];
      }
      return String(finding.arguments[Number(argument[1])] ?? '')
        .split(' / ')
        .flatMap((name, index): MessagePart[] => (index === 0 ? [] : [{ text: ' / ', code: false }]).concat({ text: name, code: true }));
    });
}

// « Rule audit.references v1 ».
export function ruleText(label: Label, finding: Pick<AuditFinding, 'citation'>): string {
  return label('ui.audit.citation', finding.citation);
}

// When the latest of these audits ran, « today 14:02 »; none before any audit.
export function latestAudit(label: Label, contracts: Pick<AuditSummary, 'auditedAt'>[], now: Date = new Date()): string | null {
  const latest = contracts.map(contract => contract.auditedAt).sort((one, other) => one.localeCompare(other)).at(-1);
  return latest ? label('ui.audit.lastAudit', lastAudit(label, latest, now)) : null;
}

// The rules the team disabled, each with its version; none when it disabled none (E1.18).
export function disabledText(label: Label, overview: Pick<AuditOverview, 'disabledRules'> | null | undefined): string | null {
  return overview?.disabledRules.length ? label('ui.audit.disabledList', overview.disabledRules.join(', ')) : null;
}

// « Fix 2 findings »: what Foundry can correct in the contract, nothing when it can correct none.
export function fixText(label: Label, preview: Pick<CorrectionPreview, 'corrected'> | null): string | null {
  return preview && preview.corrected > 0 ? counted(label, 'ui.audit.fix', preview.corrected) : null;
}
