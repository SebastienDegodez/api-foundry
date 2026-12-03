// What the Audit screen shows (PRD §19, Audit des contrats; E1.9), read from
// the HTTP resources: the page writes the findings Foundry returns, it never
// judges a contract itself.

export const AUDITS = '/api/audits';
export const RULES = `${AUDITS}/rules`;

export function findingsPath(key) {
  return `${AUDITS}/findings?contract=${encodeURIComponent(key)}`;
}

export function sarifPath(key) {
  return `${AUDITS}/sarif?contract=${encodeURIComponent(key)}`;
}

// The figure of the Audit tab: every finding of the last audits.
export function auditCount(overview) {
  return (overview?.contracts ?? []).reduce((sum, contract) => sum + contract.errors + contract.warnings, 0);
}

// Zone 2: where a contract was read and its part (E2.4): « Microcks ·
// primary », « git · primary », « Microcks · secondary », « git · no Microcks
// copy ». When an API is both in Microcks and in git, the team's repository is
// its primary source, the one Foundry changes through a pull request, and the
// Microcks copy its secondary; a copy alone is its own primary source, and a
// file of git without a copy in Microcks says so.
export function sourceText(label, contract, contracts = []) {
  return `${label(`ui.audit.source.kind.${contract.source}`)} · ${label(`ui.audit.role.${sourceRole(contract, contracts)}`)}`;
}

export function sourceRole(contract, contracts = []) {
  const sameApi = other => other.key !== contract.key && other.apiName === contract.apiName
    && other.apiVersion === contract.apiVersion;
  const inMicrocks = contracts.some(other => sameApi(other) && other.source === 'microcks');
  const inRepository = contracts.some(other => sameApi(other) && other.source !== 'microcks');
  if (contract.source === 'microcks') {
    return inRepository ? 'secondary' : 'primary';
  }
  return inMicrocks ? 'primary' : 'noMicrocksCopy';
}

// Zone 2: the file a contract was read from, for its tooltip: none for Microcks.
export function sourceFile(contract) {
  return contract.source === 'microcks' ? '' : contract.artifact;
}

// Zone 2: a count of errors or warnings, ✕ or ! when some, ✓ when none.
export function tally(count, level) {
  if (count === 0) {
    return { mark: '✓', count, kind: 'none' };
  }
  return { mark: level === 'error' ? '✕' : '!', count, kind: level };
}

function sameDay(one, other) {
  return one.getFullYear() === other.getFullYear() && one.getMonth() === other.getMonth()
    && one.getDate() === other.getDate();
}

// Zone 2: « today 14:02 », « yesterday », or the date of an older audit, in
// the person's own time zone.
export function lastAudit(label, auditedAt, now = new Date()) {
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

// Zone 3: the place of a finding, its operation (« POST /orders ») or
// component, or how many when there are several (« 3 operations »).
export function where(label, finding) {
  const places = finding.places;
  if (places.length === 1) {
    return { text: places[0].site, code: true };
  }
  const key = places.every(place => place.kind === 'operation') ? 'ui.audit.where.operations'
    : 'ui.audit.where.places';
  return { text: label(key, places.length), code: false };
}

// Zone 3: the rule's message, its arguments as code (« Inconsistent naming
// orderId / order_id »), in parts the page writes one by one.
export function messageParts(labels, finding) {
  const pattern = labels[`ui.audit.rule.${finding.rule}`] ?? finding.rule;
  return pattern.split(/(\{\d+\})/).filter(part => part !== '').flatMap(part => {
    const argument = /^\{(\d+)\}$/.exec(part);
    if (!argument) {
      return [{ text: part, code: false }];
    }
    return String(finding.arguments[Number(argument[1])] ?? '').split(' / ')
      .flatMap((name, index) => (index === 0 ? [] : [{ text: ' / ', code: false }]).concat({ text: name, code: true }));
  });
}

// Zone 3: why the rule matters, then the rule and its version.
export function explanation(label, finding) {
  return label('ui.audit.why', label(`ui.audit.why.${finding.rule}`), finding.citation);
}

// Zone 1: how many rules the team disabled (« 1 rule disabled »), none when
// it disabled none (E1.18).
export function disabledText(label, overview) {
  const count = overview?.disabledRules?.length ?? 0;
  if (count === 0) {
    return null;
  }
  return count === 1 ? label('ui.audit.disabled') : label('ui.audit.disabledMany', count);
}

// Context, zone 2: a rule's level as the Audit screen marks it (✕ Error,
// ! Warning, – Disabled).
export function settingMark(setting) {
  return { error: '✕', warning: '!', disabled: '–' }[setting] ?? '';
}

// Context, zone 2: what a rule checks, with the OWASP category of a security
// rule (« Authentication missing · API2:2023 »).
export function ruleTitle(label, rule) {
  const title = label(`ui.audit.title.${rule.rule}`);
  return rule.category ? `${title} · ${rule.category}` : title;
}
