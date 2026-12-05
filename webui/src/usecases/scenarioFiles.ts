// Ported from foundry-app/src/main/webui/src/lib/scenarioFiles.js by scripts/migration/svelte2react.mjs
// Step 2 of Generate (PRD §19 Générer zone 5, E1.3): the .feature files
// attached, each checked against the chosen contract before it is sent. A
// file is « checking », « accepted » (its scenarios and the operations they
// link to; sent while it stays ticked) or « refused » (its reason; never sent).
// Every text derives from the current label, so it follows the language.
// The forms and the paths of the checks and of the generation are the HTTP adapter's.
import type { ScenarioFileSummary } from '../ports/FoundryApi';
import type { Label } from './labels';

export const MOST_FILES = 20;

const REFUSALS = ['ScenarioFileWithoutScenario', 'ScenarioFileNotText', 'ScenarioFileTooLong', 'TooManyScenarioFiles'];

export type ScenarioState = 'checking' | 'accepted' | 'refused';

// A feature file attached: checked (state), ticked (chosen), with the number of its latest check.
export type ScenarioEntry = {
  path: string;
  file: File;
  state: ScenarioState;
  chosen: boolean;
  check?: number;
  scenarios?: number;
  operations?: number;
  reason?: string;
  message?: string;
};

// What the helpers read of an entry; the tests give only what each case needs.
type Named = { path: string };

export function pathOf(file: File): string {
  return file.webkitRelativePath || file.name;
}

// The files newly picked, after those already attached: a file of the same
// path replaces the earlier one; beyond the bound, refused unsent.
export function attach(attached: ScenarioEntry[], picked: Iterable<File>): ScenarioEntry[] {
  const files = [...picked];
  const paths = new Set(files.map(pathOf));
  const kept = attached.filter(entry => !paths.has(entry.path));
  const room = MOST_FILES - kept.filter(entry => entry.state !== 'refused').length;
  return [...kept, ...files.map((file, rank): ScenarioEntry => (rank < room
    ? { path: pathOf(file), file, state: 'checking', chosen: true }
    : { path: pathOf(file), file, state: 'refused', chosen: false, reason: 'TooManyScenarioFiles', message: '' }))];
}

export function accepted<E extends Named>(entry: E, summary: Pick<ScenarioFileSummary, 'scenarios' | 'linkedOperations'>) {
  return { ...entry, state: 'accepted' as const, scenarios: summary.scenarios, operations: summary.linkedOperations };
}

export function refused<E extends Named>(entry: E, error: { reason?: string | undefined; message?: string | undefined }) {
  return { ...entry, state: 'refused' as const, reason: error.reason ?? '', message: error.message ?? '' };
}

// The files sent with the generation: accepted and still ticked.
export function sent<E extends { state?: string; chosen?: boolean }>(entries: E[]): E[] {
  return entries.filter(entry => entry.state === 'accepted' && entry.chosen);
}

// « 3 scenarios · linked to 3 operations », « 1 scenario · not linked to this
// contract », or the cause of a refusal. « linked » agrees with the scenarios
// (« 1 scénario · relié », « 2 scénarios · reliés »), the noun with the
// operations.
export function describeFile(label: Label, entry: Named & Partial<Omit<ScenarioEntry, 'path'>>): string {
  if (entry.state === 'checking') {
    return label('ui.generate.scenarios.checking');
  }
  if (entry.state === 'refused') {
    return REFUSALS.includes(entry.reason ?? '')
      ? label(`ui.generate.scenarios.refused.${entry.reason}`, entry.path, MOST_FILES)
      : label('ui.generate.scenarios.refused', entry.path, entry.message);
  }
  const count = entry.scenarios === 1 ? 'one' : 'many';
  const scenarios = label(`ui.generate.scenarios.${count}`, entry.scenarios);
  if (entry.operations === 0) {
    return `${scenarios} · ${label(`ui.generate.scenarios.notLinked.${count}`)}`;
  }
  const operations = label(entry.operations === 1 ? 'ui.generate.scenarios.operations.one'
    : 'ui.generate.scenarios.operations.many', entry.operations);
  return `${scenarios} · ${label(`ui.generate.scenarios.linked.${count}`, operations)}`;
}
