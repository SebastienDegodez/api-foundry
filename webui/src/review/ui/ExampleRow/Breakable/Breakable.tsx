import { Fragment } from 'react';

export type BreakableProps = { parts: string[] };

// A long reference that may wrap only between its parts, never inside a word.
export const Breakable = ({ parts }: BreakableProps) => (
  <>
    {parts.map((part, index) => (
      <Fragment key={index}>{index > 0 ? <wbr /> : null}{part}</Fragment>
    ))}
  </>
);
