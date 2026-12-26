// What a person copies to generate a typed client (FR-401, FR-411), the same on the « SDK » panel of an API and in « Vos outils »
// of a partner company: the command Foundry answers with their words in it, and the packages of Kiota as their package manager
// writes them.
import type { ClientLanguage } from './foundry';
import type { Label } from './labels';
import { shellWord } from './shell';

// The command Foundry answers, with the words of the person in it as a shell reads them, so that the command copied is the
// command typed: the name of the API and, for the operations called alone (EP-004-S04), an operationId.
export function commandOf(template: string, words: { api: string; operation?: string }): string {
  return template.replace(/\{(api|operation)\}/g, (kept, word: 'api' | 'operation') => (words[word] === undefined ? kept : shellWord(words[word])));
}

// The packages of Kiota: what to do with them, and the command that installs them or the list of what to declare.
export type ClientPackages = { title: string; install: string | null; list: string[] };

// How each package manager writes a package at its version; as Kiota names it when Foundry knows no other way.
const PACKAGE_LINES: Record<string, (found: { name: string; version: string }) => string> = {
  python: found => `${found.name}==${found.version}`,
  java: found => `${found.name}:${found.version}`,
};

export function packagesOf(label: Label, { language, packages }: ClientLanguage): ClientPackages {
  const lineOf = PACKAGE_LINES[language] ?? (found => `${found.name} ${found.version}`);
  const list = packages.map(found => lineOf(found));
  const title = label(`ui.sdk.packages.${language}`);
  return language === 'python' ? { title, install: ['pip install', ...list.map(shellWord)].join(' '), list: [] } : { title, install: null, list };
}
