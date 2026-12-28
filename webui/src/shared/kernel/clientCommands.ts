// What a person copies to generate a typed client (FR-401, FR-411), the same on the « SDK » panel of an API and in « Vos outils »
// of a partner company: the command Foundry answers with their words in it, and the packages of Kiota as their package manager
// writes them.
import type { ClientMaturity, OfferedLanguage } from './foundry';
import type { Label } from './labels';
import { shellWord } from './shell';

// The command Foundry answers, with the words of the person in it as a shell reads them, so that the command copied is the
// command typed: the name of the API and, for the operations called alone (EP-004-S04), an operationId.
export function commandOf(template: string, words: { api: string; operation?: string }): string {
  return template.replace(/\{(api|operation)\}/g, (kept, word: 'api' | 'operation') => (words[word] === undefined ? kept : shellWord(words[word])));
}

// The packages of Kiota: what to do with them, and the command that installs them or the list of what to declare.
export type ClientPackages = { title: string; install: string | null; list: string[] };

// How each package manager writes a package at its version, and the command that installs them when it has one; as Kiota names
// a package when Foundry knows no other way.
type PackageManager = { mark: string; install: string | null };
const PACKAGE_MANAGERS: Record<string, PackageManager> = {
  java: { mark: ':', install: null },
  python: { mark: '==', install: 'pip install' },
  typescript: { mark: '@', install: 'npm install' },
  go: { mark: '@', install: 'go get' },
  php: { mark: ':', install: 'composer require' },
  ruby: { mark: ':', install: 'gem install' },
  dart: { mark: ':', install: 'dart pub add' },
};
const BY_HAND: PackageManager = { mark: ' ', install: null };

export function packagesOf(label: Label, { language, packages }: Pick<OfferedLanguage, 'language' | 'packages'>): ClientPackages {
  const { mark, install } = PACKAGE_MANAGERS[language] ?? BY_HAND;
  const list = packages.map(found => `${found.name}${mark}${found.version}`);
  const title = label(`ui.sdk.packages.${language}`);
  return install ? { title, install: [install, ...list.map(shellWord)].join(' '), list: [] } : { title, install: null, list };
}

// What is said of a language beside its name: how far Kiota has brought it, nothing when it is stable, and whether Foundry
// proved its client against a mock.
export type LanguageMentions = { maturity: string | null; proof: string; proved: boolean };

export function mentionsOf(label: Label, maturity: ClientMaturity, proved: boolean): LanguageMentions {
  return {
    maturity: maturity === 'stable' ? null : label(`ui.sdk.maturity.${maturity}`),
    proof: label(proved ? 'ui.sdk.proved' : 'ui.sdk.notProved'),
    proved,
  };
}
