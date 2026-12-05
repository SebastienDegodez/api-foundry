// Ported from foundry-app/src/main/webui/src/lib/audit.js: what the Audit screen shows (PRD §19, Audit des contrats;
// E1.9), read from the HTTP resources: the page writes the findings Foundry returns, it never judges a contract itself.
// The paths of the resources are the HTTP adapter's.
import type { AuditFinding, AuditPlace, AuditOverview, AuditRule, AuditSummary } from '../ports/FoundryApi';
import type { Label, Labels } from './labels';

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

type Named = Pick<AuditSummary, 'apiName' | 'apiVersion' | 'common'>;

// Zone 2: the note under the list for its common APIs, one line for all of them, none without.
export function commonNote(label: Label, contracts: Named[] | null | undefined): string | null {
  const common = (contracts ?? []).filter(contract => contract.common).map(contract => `${contract.apiName} ${contract.apiVersion}`);
  if (common.length === 0) {
    return null;
  }
  return common.length === 1 ? label('ui.ownership.commonWarning', common[0]) : label('ui.audit.commonMany', common.join(', '));
}

// Zone 2: the file a contract was read from, for its tooltip: none for Microcks.
export function sourceFile(contract: Pick<AuditSummary, 'source' | 'artifact'>): string {
  return contract.source === 'microcks' ? '' : contract.artifact;
}

export type Tally = { mark: string; count: number; kind: string };

// Zone 2: a count of errors or warnings, ✕ or ! when some, ✓ when none.
export function tally(count: number, level: string): Tally {
  if (count === 0) {
    return { mark: '✓', count, kind: 'none' };
  }
  return { mark: level === 'error' ? '✕' : '!', count, kind: level };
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

// Zone 3: why the rule matters, then the rule and its version.
export function explanation(label: Label, finding: Pick<AuditFinding, 'rule' | 'citation'>): string {
  return label('ui.audit.why', label(`ui.audit.why.${finding.rule}`), finding.citation);
}

// Zone 1: how many rules the team disabled (« 1 rule disabled »), none when it disabled none (E1.18).
export function disabledText(label: Label, overview: Pick<AuditOverview, 'disabledRules'> | null | undefined): string | null {
  const count = overview?.disabledRules?.length ?? 0;
  if (count === 0) {
    return null;
  }
  return count === 1 ? label('ui.audit.disabled') : label('ui.audit.disabledMany', count);
}

// Context, zone 2: a rule's level as the Audit screen marks it (✕ Error, ! Warning, – Disabled).
export function settingMark(setting: string): string {
  return ({ error: '✕', warning: '!', disabled: '–' } as Record<string, string>)[setting] ?? '';
}

// Context, zone 2: what a rule checks, with the OWASP category of a security rule (« Authentication missing · API2:2023 »).
export function ruleTitle(label: Label, rule: Pick<AuditRule, 'rule' | 'category'>): string {
  const title = label(`ui.audit.title.${rule.rule}`);
  return rule.category ? `${title} · ${rule.category}` : title;
}
