import type { Label } from '../../shared/kernel/labels';
import './ReaderNotice.css';

export const READER_NOTICE = 'reader-notice';

export type ReaderNoticeProps = { label: Label; teamSpace: string };

// Why the actions of every screen are disabled for a reader of the team space (A2.2), above the screen: the right missing
// and who gives it. Each disabled button is described by this text.
export const ReaderNotice = ({ label, teamSpace }: ReaderNoticeProps) => (
  <p id={READER_NOTICE} className="reader-notice">
    <strong>{label('ui.reader.title', teamSpace)}</strong>
    {' '}<span>{label('ui.reader.missing')}</span>
  </p>
);
