// Step 2 of Generate (PRD §19 Générer zone 5, E1.3): the .feature files
// attached, each checked against the chosen contract before it is sent. A
// file is « checking », « accepted » (its scenarios and the operations they
// link to; sent while it stays ticked) or « refused » (its reason; never sent).
// Every text derives from the current label, so it follows the language.

export const SCENARIO_CHECK = '/api/proposals/scenarios/check';
export const SCENARIO_GENERATION = '/api/proposals/scenarios';
export const MOST_FILES = 20;

const REFUSALS = ['ScenarioFileWithoutScenario', 'ScenarioFileNotText', 'ScenarioFileTooLong', 'TooManyScenarioFiles'];

// The chosen contract in a form: the API Microcks imported, else the file.
export function withContract(form, chosenApi, contractFile) {
  if (chosenApi) {
    form.append('name', chosenApi.name);
    form.append('version', chosenApi.version);
    return form;
  }
  form.append('contract', contractFile);
  return form;
}

export function pathOf(file) {
  return file.webkitRelativePath || file.name;
}

// The files newly picked, after those already attached: a file of the same
// path replaces the earlier one; beyond the bound, refused unsent.
export function attach(attached, picked) {
  const paths = new Set([...picked].map(pathOf));
  const kept = attached.filter(entry => !paths.has(entry.path));
  const room = MOST_FILES - kept.filter(entry => entry.state !== 'refused').length;
  return [...kept, ...[...picked].map((file, rank) => (rank < room
    ? { path: pathOf(file), file, state: 'checking', chosen: true }
    : { path: pathOf(file), file, state: 'refused', reason: 'TooManyScenarioFiles', message: '' }))];
}

export function checkForm(chosenApi, contractFile, entry) {
  const form = withContract(new FormData(), chosenApi, contractFile);
  form.append('feature', entry.file);
  form.append('featurePath', entry.path);
  return form;
}

export function accepted(entry, summary) {
  return { ...entry, state: 'accepted', scenarios: summary.scenarios, operations: summary.linkedOperations };
}

export function refused(entry, error) {
  return { ...entry, state: 'refused', reason: error.reason ?? '', message: error.message ?? '' };
}

// The files sent with the generation: accepted and still ticked.
export function sent(entries) {
  return entries.filter(entry => entry.state === 'accepted' && entry.chosen);
}

export function generationForm(chosenApi, contractFile, entries) {
  const form = withContract(new FormData(), chosenApi, contractFile);
  sent(entries).forEach(entry => {
    form.append('features', entry.file);
    form.append('featurePaths', entry.path);
  });
  return form;
}

// « 3 scenarios · linked to 3 operations », « 1 scenario · not linked to this
// contract », or the cause of a refusal. « linked » agrees with the scenarios
// (« 1 scénario · relié », « 2 scénarios · reliés »), the noun with the
// operations.
export function describeFile(label, entry) {
  if (entry.state === 'checking') {
    return label('ui.generate.scenarios.checking');
  }
  if (entry.state === 'refused') {
    return REFUSALS.includes(entry.reason)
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
