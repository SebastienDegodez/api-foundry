import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { ignoredSwitch } from './context.js';
import { refusalText } from './foundry.js';
import { labelOf } from './labels.js';
import { checkLines, failedCheckNames, proposers } from './preview.js';

// The page's labels as /api/messages serves them: the ui.* keys of each
// message file, an apostrophe written twice read once.
function dictionary(file) {
  const path = new URL(`../../../resources/i18n/${file}`, import.meta.url);
  return Object.fromEntries(readFileSync(path, 'utf8').split('\n')
    .filter(line => line.startsWith('ui.') && line.includes('='))
    .map(line => [line.slice(0, line.indexOf('=')), line.slice(line.indexOf('=') + 1).replaceAll("''", "'")]));
}

const LANGUAGES = {
  en: dictionary('messages.properties'),
  fr: dictionary('messages_fr.properties')
};
const writer = labels => (key, ...parameters) => labelOf(labels, key, ...parameters);

// What the server answered in English, while the person has picked another
// language since: the page writes it again from the codes and parameters.
const REFUSAL = { reason: 'RepositoryOwnedByAnotherTeam', parameters: ['payments/claims-api', 'payments-team'],
  message: 'The repository payments/claims-api belongs to the team payments-team: only its team proposes examples of its contracts and opens pull requests onto it' };
const CHECKS = [
  { check: 'openapi-valid', name: 'OpenAPI valid', outcome: 'passed', findings: [] },
  { check: 'api-examples-v1alpha1', name: 'APIExamples valid against v1alpha1', outcome: 'passed', findings: [] },
  { check: 'operation-keys', name: 'Operation keys match the contract', outcome: 'failed', findings: [
    { reason: 'UnknownOperation', path: 'order.examples.yaml', detail: 'GET /unknown', fails: true,
      message: 'order.examples.yaml: operation GET /unknown is not in the contract' }] },
  { check: 'no-secret', name: 'No secret', outcome: 'flagged', findings: [
    { reason: 'SecretSuspected', path: 'order.examples.yaml', detail: 'iban', fails: false, message: 'looks like a credential' }] },
  { check: 'ai-file-flagged', name: 'AI file flagged', outcome: 'passed', findings: [] }
];

describe('the texts Foundry computes, written by the page in the language of the picker', () => {
  const en = writer(LANGUAGES.en);
  const fr = writer(LANGUAGES.fr);

  it('write the refusal of a repository another team owns in each language', () => {
    expect(refusalText(en, LANGUAGES.en, REFUSAL)).toBe(REFUSAL.message);
    expect(refusalText(fr, LANGUAGES.fr, REFUSAL)).toBe("Le dépôt payments/claims-api appartient à l'équipe payments-team : "
      + 'seule son équipe propose les exemples de ses contrats et y ouvre des pull requests');
  });

  it('keep the message Foundry sent for a reason the page does not know', () => {
    expect(refusalText(fr, LANGUAGES.fr, { reason: 'Unheard', parameters: [], message: 'sent text' })).toBe('sent text');
    expect(refusalText(fr, LANGUAGES.fr, { reason: 'Unheard', message: 'sent text' })).toBe('sent text');
  });

  it('write the name of each check before delivery from its code', () => {
    expect(checkLines(en, LANGUAGES.en, CHECKS).map(check => check.name)).toEqual(['OpenAPI valid',
      'APIExamples valid against v1alpha1', 'Operation keys match the contract', 'No secret', 'AI file flagged']);
    expect(checkLines(fr, LANGUAGES.fr, CHECKS).map(check => check.name)).toEqual(['OpenAPI valide',
      'APIExamples valides contre v1alpha1', "Clés d'opération conformes au contrat", 'Absence de secret',
      'Fichier IA signalé']);
  });

  it('write the findings of a check from their reason, file and detail', () => {
    const [, , operationKeys, noSecret] = checkLines(fr, LANGUAGES.fr, CHECKS);
    expect(operationKeys.failing).toEqual(["order.examples.yaml : l'opération GET /unknown n'est pas dans le contrat"]);
    expect(noSecret.flagging).toEqual(["order.examples.yaml : ressemble à un identifiant (iban), vérifiez que c'est un exemple"]);
    expect(checkLines(en, LANGUAGES.en, CHECKS)[2].failing)
      .toEqual(['order.examples.yaml: operation GET /unknown is not in the contract']);
  });

  it('name the failed checks in the language of the picker', () => {
    expect(failedCheckNames(en, LANGUAGES.en, CHECKS)).toEqual(['Operation keys match the contract']);
    expect(failedCheckNames(fr, LANGUAGES.fr, CHECKS)).toEqual(["Clés d'opération conformes au contrat"]);
  });

  it('write the warnings of disabledAlgorithms in each language', () => {
    const unknown = { name: 'boundary.vales', reason: 'UNKNOWN' };
    const always = { name: 'traffic.dedup', reason: 'ALWAYS_ON' };
    expect(ignoredSwitch(en, unknown))
      .toBe('disabledAlgorithms names boundary.vales, which is no algorithm of the catalogue: nothing is switched off.');
    expect(ignoredSwitch(fr, unknown))
      .toBe("disabledAlgorithms nomme boundary.vales, qui n'est aucun algorithme du catalogue : rien n'est désactivé.");
    expect(ignoredSwitch(en, always))
      .toBe('disabledAlgorithms names traffic.dedup, which no technique selects: it cannot be switched off and stays on.');
    expect(ignoredSwitch(fr, always))
      .toBe("disabledAlgorithms nomme traffic.dedup, qu'aucune technique ne sélectionne : il ne peut pas être désactivé et reste actif.");
  });

  it('cite each proposer of a preview, by its algorithm or else its technique', () => {
    const changes = [{ reason: 'nominal', algorithm: null }, { reason: 'boundary-values', algorithm: 'boundary.values v1' },
      { reason: 'boundary-values', algorithm: 'boundary.values v1' }, { reason: 'nominal', algorithm: null }];
    expect(proposers(LANGUAGES.en, changes)).toEqual(['Nominal', 'boundary.values v1']);
    expect(proposers(LANGUAGES.fr, changes)).toEqual(['Nominal', 'boundary.values v1']);
    expect(proposers(LANGUAGES.fr, [])).toEqual([]);
  });
});
