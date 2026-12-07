import type { ContextViewModel } from '../../useContextViewModel';

type Dictionaries = NonNullable<ContextViewModel['zones']>['dictionaries'];

export type DictionaryEditorProps = {
  label: ContextViewModel['label'];
  editor: NonNullable<Dictionaries['editor']>;
};

// The text of the dictionary being edited, previewed as the pull request it would open, with the flags of that preview.
export const DictionaryEditor = ({ label, editor }: DictionaryEditorProps) => (
  <div className="editor">
    <label htmlFor="dictionary-text">{editor.heading}</label>
    <textarea id="dictionary-text" rows={10} spellCheck={false} value={editor.text} disabled={editor.disabled}
      onChange={event => editor.setText(event.target.value)} />
    <p className="hint">{label('ui.context.contentHint')}</p>
    <div className="buttons">
      <button type="button" className="primary" disabled={editor.disabled} onClick={editor.preview}>{label('ui.context.previewPullRequest')}</button>
      {' '}<button type="button" className="secondary" disabled={editor.disabled} onClick={editor.cancel}>{label('ui.context.cancel')}</button>
    </div>
    {editor.refused ? <p className="refused" role="alert">{editor.refused}</p> : null}
    {editor.flags.length ? (
      <ul className="flags" role="status" aria-label={label('ui.context.flags')}>
        {editor.flags.map((message, index) => <li key={index}>{message}</li>)}
      </ul>
    ) : null}
  </div>
);
