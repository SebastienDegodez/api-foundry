import type { ReactNode } from 'react';
import { ReadOnlyReason } from '../shared/ChangeButton/ChangeButton';
import { GivenApis } from '../shared/OfOneApi/OfOneApi';

// The page as a reader of the team space who was given these APIs has it (A2.2): the « wrapper » of a render.
export const readerGiven = (...apis: string[]) => ({ children }: { children: ReactNode }) => (
  <ReadOnlyReason value="why"><GivenApis value={apis}>{children}</GivenApis></ReadOnlyReason>
);
