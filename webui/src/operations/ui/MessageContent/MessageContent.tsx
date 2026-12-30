import type { Label } from '../../../shared/kernel/labels';
import { FieldTable } from '../../../shared/FieldTable/FieldTable';
import type { ContentView } from '../../application/channels';

// The content of a message, or its headers: what it is, or why its fields are not shown, then its fields.
export const MessageContent = ({ label, title, content }: { label: Label; title: string; content: ContentView }) => (
  <>
    <h5>{title}</h5>
    <p className="shape">{content.text}</p>
    {content.rows.length > 0 ? <FieldTable label={label} name={title} rows={content.rows} /> : null}
  </>
);
