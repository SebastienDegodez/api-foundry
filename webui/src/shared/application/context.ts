// The Context screen (PRD §19, Contexte; E5.3) as pure functions, what the person reads of the team folder and of the
// pull request a change would open. Every rule of the change (empty line, threshold range, changed lines) is
// Foundry's: the screen only shows its answers. The name of the forge on the button is forge.ts's forgeName.
import type {
  AiEngines,
  AlgorithmRow,
  AuditRule,
  IgnoredSwitch,
  LearnedValue,
  ObservedValue,
  RefusedSkill,
  Repository,
  TeamSkill
} from '../kernel/foundry';
import type { Label } from '../kernel/labels';

// « 3 values », « 1 value ».
export function valueCount(label: Label, values: number): string {
  return values === 1 ? label('ui.context.oneValue') : label('ui.context.valueCount', values);
}

// A repository the team space allows as the value of an option, and back.
export function repositoryOption(repository: Repository): string {
  return `${repository.forge}:${repository.name}`;
}

export function chosenRepository(option: string): Repository {
  const separator = option.indexOf(':');
  return { forge: option.slice(0, separator), name: option.slice(separator + 1) };
}

// The slider and the value next to it show the threshold with two decimals.
export function thresholdText(value: string | number): string {
  const number = Number(value);
  return Number.isFinite(number) ? number.toFixed(2) : String(value);
}

// A switch of disabledAlgorithms the team's configuration names and Foundry ignores (zone 2), written from its reason,
// UNKNOWN or ALWAYS_ON, and the name given, in the language the person has now.
export function ignoredSwitch(label: Label, ignored: IgnoredSwitch): string {
  return label(`ui.context.algorithms.ignored.${ignored.reason}`, ignored.name);
}

// Zone 6, « AI, optional » (E4.5): each engine the instance enables for this team space, then « No AI », the one the
// team space uses marked. Nothing is chosen here: the team names its engine under the key ai of .foundry/config.yaml,
// among those the administration enables for it.
export type EngineRow = { provider: string | null; model: string | null; used: boolean };

export function aiEngineRows(aiEngines: Pick<AiEngines, 'engines'> & { chosen?: string | null }): EngineRow[] {
  const chosen = aiEngines.chosen ?? null;
  return [
    ...aiEngines.engines.map(engine => ({ provider: engine.provider, model: engine.model, used: engine.provider === chosen })),
    { provider: null, model: null, used: chosen === null }
  ];
}

// The engine as its users name it, in their language when the message file names it (« OpenAI-compatible endpoint »);
// an unknown provider as it is.
export function engineName(label: Label, provider: string | null): string {
  if (provider === null) {
    return label('ui.context.ai.none');
  }
  const key = `ui.ai.provider.${provider}`;
  const named = label(key);
  if (named && named !== key) {
    return named;
  }
  return ({ 'copilot-cli': 'GitHub Copilot CLI' } as Record<string, string>)[provider] ?? provider;
}

// Zone 4, « Memory » (E4.2): one row per value the team's memory proposes, keyed by its field and value; « 3× », the
// times the team confirmed it.
export function memoryKey(learned: Pick<LearnedValue, 'field' | 'value'>): string {
  return `${learned.field}\n${learned.value}`;
}

export function seenTimes(label: Label, confirmations: number): string {
  return label('ui.context.memory.times', confirmations);
}

// Zone 4, « Memory », values seen in traffic (E4.7): one row per value the traffic proposes to a dictionary, keyed by
// its field, value and dictionary; « 12× », the calls it was seen in.
export function trafficValueKey(observed: Pick<ObservedValue, 'field' | 'value' | 'dictionary'>): string {
  return `${observed.field}\n${observed.value}\n${observed.dictionary}`;
}

// Zone 5, « Skills and agents » (E4.1): where a skill comes from, « Company » or « Team · .foundry/skills/ », as the
// mock-up names it.
export function skillOrigin(label: Label, skill: Pick<TeamSkill, 'from'>): string {
  return label(skill.from === 'company' ? 'ui.context.skills.company' : 'ui.context.skills.team');
}

// A skill, or a refused file, keyed by where it comes from and its file.
export function skillKey(skill: Pick<TeamSkill | RefusedSkill, 'from' | 'file'>): string {
  return `${skill.from}:${skill.file}`;
}

// The commit a skill was read at, by its first 7 characters as a value cites it; nothing for a folder that is no
// checkout.
export function skillCommit(skill: Pick<TeamSkill, 'commit'>): string | null {
  return skill.commit ? skill.commit.slice(0, 7) : null;
}

// Why a file was refused, in the person's language; an unknown code as it is.
export function skillRefusal(label: Label, refused: Pick<RefusedSkill, 'reason'>): string {
  const key = `ui.context.skills.reason.${refused.reason}`;
  const named = label(key);
  return named && named !== key ? named : refused.reason;
}

// Skills act only through the AI: whether the space uses one.
export function usesAi(aiEngines: Partial<AiEngines> | null | undefined): boolean {
  return Boolean(aiEngines && aiEngines.chosen);
}

// The flags of a change (E1.10): a value of a team dictionary that looks like a credential does not stop the change;
// the screen shows Foundry's warning.
export function flagMessages(preview: { flags?: { message: string }[] } | null | undefined): string[] {
  return (preview?.flags ?? []).map(flag => flag.message);
}

// What a change was made from: a dictionary of the editor, the threshold, a learned value or a value seen in traffic.
export type ChangeFrom = 'dictionary' | 'threshold' | 'memory';

// The flags shown beside the dictionary editor: only those of a preview made from the editor, never those of a preview
// of the memory or of the traffic.
export function editorFlags(
  preview: { flags?: { message: string }[] } | null | undefined,
  previewFrom: string | null
): string[] {
  return previewFrom === 'dictionary' ? flagMessages(preview) : [];
}

// Zone 2, « Algorithms » (E1.12): what an algorithm does, in the person's language when the message file describes it;
// an algorithm a company added without a description shows none.
export function algorithmDescription(label: Label, algorithm: string): string {
  const key = `ui.context.algorithms.what.${algorithm}`;
  const described = label(key);
  return described && described !== key ? described : '';
}

// Zone 2: « v1 », the version as the catalogue writes it.
export function algorithmVersion(row: Pick<AlgorithmRow, 'version'>): string {
  return `v${row.version}`;
}

// Zone 2: a state, « on », « off », « always » (no technique runs the algorithm, so no configuration
// switches it off).
export type AlgorithmState = 'on' | 'off' | 'always';

const ALGORITHM_STATES: Record<AlgorithmRow['state'], AlgorithmState> = { ON: 'on', OFF: 'off', ALWAYS_ON: 'always' };

export function algorithmState(row: Pick<AlgorithmRow, 'state'>): AlgorithmState {
  return ALGORITHM_STATES[row.state];
}

// Zone 2: a row of the catalogue, keyed by its identifier and version.
export function algorithmKey(row: Pick<AlgorithmRow, 'algorithm' | 'version'>): string {
  return `${row.algorithm} ${row.version}`;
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
