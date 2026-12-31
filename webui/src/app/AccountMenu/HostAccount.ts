import { createContext } from 'react';

// What the page of Foundry tells of the person and of their choices, which it keeps in the browser: who is signed in and how
// to sign them out, the languages it offers, the colours shown. Inside a host page such as Microcks there is none: language,
// colours and session are the host's.
export type HostAccount = {
  // None when nobody signs in to this page.
  person: { name: string; signOut: () => void } | null;
  // Each language under its own name, as its readers call it.
  languages: { code: string; name: string }[];
  dark: boolean;
  onLanguage: (code: string) => void;
  onDark: (dark: boolean) => void;
};

export const HostAccountContext = createContext<HostAccount | null>(null);
