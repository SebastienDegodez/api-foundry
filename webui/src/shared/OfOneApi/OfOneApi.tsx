import { createContext, useContext, type ReactNode } from 'react';
import { ReadOnlyReason } from '../ChangeButton/ChangeButton';

// The APIs that a reader of the team space was given and may change all the same (A2.2); none for anyone else.
export const GivenApis = createContext<readonly string[]>([]);

export type OfOneApiProps = {
  // The API that the actions inside are about; null when only Foundry can read it, in a contract file.
  api: string | null;
  children: ReactNode;
};

// The part of a screen whose actions are about one API: a reader who was given it may use them. For a contract file, any
// API given is enough to try: Foundry reads which one it is, and refuses the others.
export const OfOneApi = ({ api, children }: OfOneApiProps) => {
  const reason = useContext(ReadOnlyReason);
  const given = useContext(GivenApis);
  const mine = api === null ? given.length > 0 : given.includes(api);
  return <ReadOnlyReason value={mine ? null : reason}>{children}</ReadOnlyReason>;
};
