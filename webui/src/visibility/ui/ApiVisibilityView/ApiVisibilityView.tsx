// The visibility of an API beside its name (A5.2, principle 7): « Visibilité : Interne » and the ⓘ icon, a disclosure button
// that opens who may read the API at each level, the level in force marked, and why only an administrator makes it public;
// the journal of the decisions; for its owner team only, the new level and « Changer la visibilité ». Every expression is a
// field of the ViewModel. The help lies over the page under the ⓘ, rather than pushing the page down.
import type { ApiVisibilityViewModel } from '../useApiVisibilityViewModel/useApiVisibilityViewModel';

export type ApiVisibilityViewProps = { viewModel: ApiVisibilityViewModel };

export const ApiVisibilityView = ({ viewModel: vm }: ApiVisibilityViewProps) => {
  const { label, form } = vm;
  if (!vm.shown) {
    return null;
  }
  return (
    <div id="api-visibility">
      <p className="level">
        <span className={`chip visibility ${vm.level}`}>{vm.levelText}</span>
        <button type="button" className="help" aria-expanded={vm.helpOpen} aria-controls="api-visibility-help"
          aria-label={label('ui.visibility.help')} title={label('ui.visibility.help')} onClick={vm.toggleHelp}>
          <span aria-hidden="true">ⓘ</span>
        </button>
      </p>
      {vm.helpOpen ? (
        <section id="api-visibility-help" aria-label={label('ui.visibility.help')}>
          <ul>
            {vm.help.map(line => (
              <li key={line.level} className={line.current ? 'current' : undefined} aria-current={line.current ? 'true' : undefined}>{line.text}</li>
            ))}
          </ul>
          <p className="admin">{label('ui.visibility.help.publicAdmin')}</p>
          {form ? (
            <form className="choose" onSubmit={event => { event.preventDefault(); vm.save(); }}>
              <label htmlFor="api-visibility-choice">{label('ui.visibility.choose')}</label>
              <select id="api-visibility-choice" className="foundry-select" value={form.chosen} disabled={form.busy || form.missingRight !== null}
                aria-describedby={form.missingRight ? 'api-visibility-missing-right' : undefined}
                onChange={event => vm.choose(event.target.value as typeof form.chosen)}>
                {form.options.map(option => <option key={option.value} value={option.value}>{option.label}</option>)}
              </select>
              <button type="submit" className="primary small" disabled={!form.canSave}
                aria-describedby={form.missingRight ? 'api-visibility-missing-right' : undefined}>{label('ui.visibility.change')}</button>
              {form.missingRight ? <p id="api-visibility-missing-right" className="missing-right">{form.missingRight}</p> : null}
            </form>
          ) : null}
          {vm.journal.length > 0 ? (
            <>
              <h3 id="api-visibility-journal">{label('ui.visibility.journal')}</h3>
              <ul className="journal" aria-labelledby="api-visibility-journal">
                {vm.journal.map(line => <li key={line}>{line}</li>)}
              </ul>
            </>
          ) : null}
        </section>
      ) : null}
    </div>
  );
};
