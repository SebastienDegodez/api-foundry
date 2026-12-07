import type { EditorView, ReviewViewModel } from '../../useReviewViewModel';

export type ExampleEditorProps = { editor: EditorView; label: ReviewViewModel['label'] };

// The editor of an example, under its row: a field per value, what the contract says of it, Accept, Save and Cancel.
export const ExampleEditor = ({ editor, label }: ExampleEditorProps) => (
  <form className="panel" aria-label={editor.heading} onSubmit={event => { event.preventDefault(); editor.save(); }}>
    {editor.fields.map(field => (
      <div key={field.path} className={`field${field.refused ? ' refused' : ''}`}>
        <label htmlFor={field.id}><code>{field.path}</code></label>
        {' '}<input id={field.id} type="text" value={field.value} onChange={event => field.change(event.target.value)}
          aria-invalid={field.invalid ? 'true' : 'false'} aria-describedby={field.describedBy} />
        {field.conformance ? (
          <p id={field.conformance.id} className={`conformance ${field.conformance.tone}`} role="status">
            {field.conformance.text}
          </p>
        ) : null}
      </div>
    ))}
    {editor.nothing ? <p className="hint">{label('ui.correct.nothing')}</p> : null}
    <div className="actions">
      <button type="button" className="primary small" disabled={editor.blocked} onClick={editor.acceptCorrected}>
        {label('ui.accept')}
      </button>
      {' '}<button type="submit" className="secondary small" disabled={editor.blocked}>{label('ui.correct.save')}</button>
      {' '}<button type="button" className="secondary small" onClick={editor.cancel}>{label('ui.cancel')}</button>
    </div>
  </form>
);
