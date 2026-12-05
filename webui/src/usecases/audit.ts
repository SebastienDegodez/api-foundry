// Ported from foundry-app/src/main/webui/src/lib/audit.js (what the Context screen uses of it, zone 2: the audit rules of
// the team with their levels, E1.18). The rest of the module (findings, SARIF, sources) comes with the Audit screen.
import type { AuditRule } from '../ports/FoundryApi';
import type { Label } from './labels';

// A rule's level as the Audit screen marks it (✕ Error, ! Warning, – Disabled).
export function settingMark(setting: string): string {
  return ({ error: '✕', warning: '!', disabled: '–' } as Record<string, string>)[setting] ?? '';
}

// What a rule checks, with the OWASP category of a security rule (« Authentication missing · API2:2023 »).
export function ruleTitle(label: Label, rule: Pick<AuditRule, 'rule' | 'category'>): string {
  const title = label(`ui.audit.title.${rule.rule}`);
  return rule.category ? `${title} · ${rule.category}` : title;
}
