import type { Label } from '../../shared/kernel/labels';
import './ReaderNotice.css';

export const READER_NOTICE = 'reader-notice';

export type ReaderNoticeProps = { label: Label; teamSpace: string; givenApis: readonly string[] };

// Why the actions of every screen are disabled for a reader of the team space (A2.2), above the screen: the right missing
// and who gives it, and the APIs they may change all the same. Each disabled button is described by this text.
export const ReaderNotice = ({ label, teamSpace, givenApis }: ReaderNoticeProps) => (
  <p id={READER_NOTICE} className="reader-notice">
    <strong>{givenApis.length > 0 ? label('ui.reader.titleExcept', teamSpace, givenApis.join(', ')) : label('ui.reader.title', teamSpace)}</strong>
    {' '}<span>{label(givenApis.length > 0 ? 'ui.reader.missingElsewhere' : 'ui.reader.missing')}</span>
  </p>
);
