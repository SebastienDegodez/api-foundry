import { describe, expect, it } from 'vitest';
import { MOST_FILES, accepted, attach, checkForm, describeFile, generationForm, refused, sent } from './scenarioFiles.js';

const LABELS = {
  'ui.generate.scenarios.checking': 'Reading…',
  'ui.generate.scenarios.one': '{0} scenario',
  'ui.generate.scenarios.many': '{0} scenarios',
  'ui.generate.scenarios.linked.one': 'relié à {0}',
  'ui.generate.scenarios.linked.many': 'reliés à {0}',
  'ui.generate.scenarios.operations.one': '{0} operation',
  'ui.generate.scenarios.operations.many': '{0} operations',
  'ui.generate.scenarios.notLinked.one': 'non relié à ce contrat',
  'ui.generate.scenarios.notLinked.many': 'non reliés à ce contrat',
  'ui.generate.scenarios.refused.ScenarioFileWithoutScenario': '{0} holds no readable Gherkin scenario',
  'ui.generate.scenarios.refused.TooManyScenarioFiles': '{0}: at most {1} files',
  'ui.generate.scenarios.refused': '{0}: {1}'
};
const label = (key, ...parameters) => parameters.reduce(
  (text, parameter, index) => text.replace(`{${index}}`, parameter), LABELS[key] ?? key);
const file = name => new File(['Feature: x'], name);

describe('the feature files of step 2 of Generate', () => {
  it('say what an accepted file gives, its participle agreeing with the scenarios (French)', () => {
    expect(describeFile(label, accepted({ path: 'claims.feature' }, { scenarios: 3, linkedOperations: 3 })))
      .toBe('3 scenarios · reliés à 3 operations');
    expect(describeFile(label, accepted({ path: 'one.feature' }, { scenarios: 1, linkedOperations: 1 })))
      .toBe('1 scenario · relié à 1 operation');
    expect(describeFile(label, accepted({ path: 'few.feature' }, { scenarios: 2, linkedOperations: 1 })))
      .toBe('2 scenarios · reliés à 1 operation');
    expect(describeFile(label, accepted({ path: 'other.feature' }, { scenarios: 2, linkedOperations: 0 })))
      .toBe('2 scenarios · non reliés à ce contrat');
    expect(describeFile(label, accepted({ path: 'lone.feature' }, { scenarios: 1, linkedOperations: 0 })))
      .toBe('1 scenario · non relié à ce contrat');
    expect(describeFile(label, { state: 'checking' })).toBe('Reading…');
  });

  it('name the cause of a refusal by its reason, else with the message Foundry wrote', () => {
    const notGherkin = refused({ path: 'claims.yaml' }, { reason: 'ScenarioFileWithoutScenario', message: 'x' });
    expect(describeFile(label, notGherkin)).toBe('claims.yaml holds no readable Gherkin scenario');
    expect(describeFile(label, refused({ path: 'a.feature' }, { message: 'Microcks unavailable' })))
      .toBe('a.feature: Microcks unavailable');
  });

  it('attach each picked file once, the same path replacing the earlier one, never more than the bound', () => {
    const first = attach([], [file('a.feature')]);
    expect(first).toMatchObject([{ path: 'a.feature', state: 'checking', chosen: true }]);
    const again = attach([{ ...first[0], state: 'accepted' }], [file('a.feature'), file('b.feature')]);
    expect(again.map(entry => [entry.path, entry.state])).toEqual([['a.feature', 'checking'], ['b.feature', 'checking']]);
    const many = attach([], Array.from({ length: MOST_FILES + 1 }, (_, rank) => file(`${rank}.feature`)));
    expect(many.filter(entry => entry.state === 'checking')).toHaveLength(MOST_FILES);
    expect(many.at(-1)).toMatchObject({ path: '20.feature', state: 'refused', reason: 'TooManyScenarioFiles' });
    expect(describeFile(label, many.at(-1))).toBe('20.feature: at most 20 files');
  });

  it('send only the accepted files still ticked, with the contract chosen in Microcks or the file', () => {
    const entries = [accepted({ path: 'a.feature', file: file('a.feature'), chosen: true }, { scenarios: 1, linkedOperations: 1 }),
      accepted({ path: 'b.feature', file: file('b.feature'), chosen: false }, { scenarios: 1, linkedOperations: 1 }),
      refused({ path: 'c.yaml', file: file('c.yaml') }, { reason: 'ScenarioFileWithoutScenario' })];
    expect(sent(entries).map(entry => entry.path)).toEqual(['a.feature']);

    const fromMicrocks = generationForm({ name: 'Order API', version: '1.3' }, null, entries);
    expect(fromMicrocks.get('name')).toBe('Order API');
    expect(fromMicrocks.get('version')).toBe('1.3');
    expect(fromMicrocks.getAll('featurePaths')).toEqual(['a.feature']);
    expect(fromMicrocks.has('contract')).toBe(false);

    const contract = file('claims-api-0.9.yaml');
    const fromFile = checkForm(null, contract, entries[2]);
    expect(fromFile.get('contract').name).toBe('claims-api-0.9.yaml');
    expect(fromFile.get('featurePath')).toBe('c.yaml');
    expect(fromFile.has('name')).toBe(false);
  });
});
