// The Context screen (PRD §19, Contexte; E5.3) as pure functions: what the
// person reads of the team folder and of the pull request a change would open.
// Every rule of the change (empty line, threshold range, changed lines) is
// Foundry's: the screen only shows its answers.

// « 3 values », « 1 value ».
export function valueCount(label, values) {
  return values === 1 ? label('ui.context.oneValue') : label('ui.context.valueCount', values);
}

// A repository the team space allows as the value of an option, and back.
export function repositoryOption(repository) {
  return `${repository.forge}:${repository.name}`;
}

export function chosenRepository(option) {
  const separator = option.indexOf(':');
  return { forge: option.slice(0, separator), name: option.slice(separator + 1) };
}

// The forge as its users name it, on the button that opens the pull request.
export function forgeName(forge) {
  return { github: 'GitHub', 'azure-devops': 'Azure DevOps' }[forge] ?? forge;
}

// One line of the diff, as a unified diff writes it: « + Paris-Brest ».
export function diffLine(line) {
  return `${{ ADDED: '+', REMOVED: '-', UNCHANGED: ' ' }[line.kind]} ${line.text}`;
}

// The class of a diff line, the same as on the delivery preview.
export function diffKind(line) {
  return line.kind.toLowerCase();
}

// The slider and the value next to it show the threshold with two decimals.
export function thresholdText(value) {
  const number = Number(value);
  return Number.isFinite(number) ? number.toFixed(2) : String(value);
}

// A switch of disabledAlgorithms the team's configuration names and Foundry
// ignores (zone 2), written from its reason, UNKNOWN or ALWAYS_ON, and the
// name given, in the language the person has now.
export function ignoredSwitch(label, ignored) {
  return label(`ui.context.algorithms.ignored.${ignored.reason}`, ignored.name);
}

// Zone 6, « AI, optional » (E4.5): each engine the instance enables for this
// team space, then « No AI », the one the team space uses marked. Nothing is
// chosen here: the team names its engine under the key ai of
// .foundry/config.yaml, among those the administration enables for it.
export function aiEngineRows(aiEngines) {
  const chosen = aiEngines.chosen ?? null;
  return [...aiEngines.engines.map(engine => ({ provider: engine.provider, model: engine.model,
    used: engine.provider === chosen })), { provider: null, model: null, used: chosen === null }];
}

// The engine as its users name it, in their language when the message file
// names it (« OpenAI-compatible endpoint »); an unknown provider as it is.
export function engineName(label, provider) {
  if (provider === null) {
    return label('ui.context.ai.none');
  }
  const key = `ui.ai.provider.${provider}`;
  const named = label(key);
  if (named && named !== key) {
    return named;
  }
  return { 'copilot-cli': 'GitHub Copilot CLI' }[provider] ?? provider;
}

// Zone 4, « Memory » (E4.2): one row per value the team's memory proposes, keyed
// by its field and value; « 3× », the times the team confirmed it.
export function memoryKey(learned) {
  return `${learned.field}\n${learned.value}`;
}

export function seenTimes(label, confirmations) {
  return label('ui.context.memory.times', confirmations);
}

// Zone 4, « Memory », values seen in traffic (E4.7): one row per value the
// traffic proposes to a dictionary, keyed by its field and value; « 12× », the
// calls it was seen in.
export function trafficValueKey(observed) {
  return `${observed.field}\n${observed.value}\n${observed.dictionary}`;
}

// Zone 5, « Skills and agents » (E4.1): where a skill comes from, « Company »
// or « Team · .foundry/skills/ », as the mock-up names it.
export function skillOrigin(label, skill) {
  return label(skill.from === 'company' ? 'ui.context.skills.company' : 'ui.context.skills.team');
}

// The commit a skill was read at, by its first 7 characters as a value cites
// it; nothing for a folder that is no checkout.
export function skillCommit(skill) {
  return skill.commit ? skill.commit.slice(0, 7) : null;
}

// Why a file was refused, in the person's language; an unknown code as it is.
export function skillRefusal(label, refused) {
  const key = `ui.context.skills.reason.${refused.reason}`;
  const named = label(key);
  return named && named !== key ? named : refused.reason;
}

// Skills act only through the AI: whether the space uses one.
export function usesAi(aiEngines) {
  return Boolean(aiEngines && aiEngines.chosen);
}

// The flags of a change (E1.10): a value of a team dictionary that looks like a
// credential does not stop the change; the screen shows Foundry's warning.
export function flagMessages(preview) {
  return (preview?.flags ?? []).map(flag => flag.message);
}

// The flags shown beside the dictionary editor: only those of a preview made
// from the editor, never those of a preview of the memory or of the traffic.
export function editorFlags(preview, previewFrom) {
  return previewFrom === 'dictionary' ? flagMessages(preview) : [];
}

// Zone 2, « Algorithms » (E1.12): what an algorithm does, in the person's
// language when the message file describes it; an algorithm a company added
// without a description shows none.
export function algorithmDescription(label, algorithm) {
  const key = `ui.context.algorithms.what.${algorithm}`;
  const described = label(key);
  return described && described !== key ? described : '';
}

// Zone 2: « v1 », the version as the catalogue writes it.
export function algorithmVersion(row) {
  return `v${row.version}`;
}

// Zone 2: the class of a state, « on », « off », « always » (no technique runs
// the algorithm, so no configuration switches it off).
export function algorithmState(row) {
  return { ON: 'on', OFF: 'off', ALWAYS_ON: 'always' }[row.state];
}

// Zone 2: a row of the catalogue, keyed by its identifier and version.
export function algorithmKey(row) {
  return `${row.algorithm} ${row.version}`;
}
