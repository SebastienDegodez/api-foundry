import { Fragment } from 'react';
import type { TextPart } from '../../../application/setup';

export type CellTextProps = { parts: TextPart[] };

// A cell's text, the names it cites written as code.
export const CellText = ({ parts }: CellTextProps) => parts.map(part => (
  <Fragment key={part.key}>{part.code ? <code>{part.text}</code> : part.text}</Fragment>
));
