// The deleted APIs in the Administration (A2.9): the API to delete, what is read before confirming, then those deleted, each with its
// version, who deleted it and the partners who will see it again once restored, and the journal. Its look is that of the assignments.
import type { ApiDeletionsPanel } from '../useApiDeletionsViewModel/useApiDeletionsViewModel';
import '../ApiAssignments/ApiAssignments.css';

export type ApiDeletionsProps = { panel: ApiDeletionsPanel };

export const ApiDeletions = ({ panel }: ApiDeletionsProps) => {
  const { label, nodeOf, form, confirmation, deleted, deciding, journal } = panel;
  return (
    <section className="card api-deletions" aria-labelledby="api-deletions-title">
      <h3 id="api-deletions-title" tabIndex={-1} ref={nodeOf('title')}>{label('ui.admin.deletions.title')}</h3>
      <p id="api-deletions-intro" className="hint">{label('ui.admin.deletions.intro')}</p>
      {panel.refusal ? <p className="refusal" role="alert">{panel.refusal}</p> : null}
      <output className="said">{panel.said}</output>
      {panel.empty ? <p className="hint">{panel.empty}</p> : null}
      {deleted.length > 0 ? (
        <ul className="apis" aria-labelledby="api-deletions-title" aria-busy={deciding}>
          {deleted.map((row, index) => (
            <li key={row.api}>
              <span className="named">{row.what} <span className="owner">· {row.trace}</span></span>
              <span id={`api-deleted-${index}-back`} className="owner">{row.back}</span>
              <button type="button" className="secondary small" aria-label={row.restoreLabel} aria-describedby={`api-deleted-${index}-back`} disabled={deciding}
                onClick={row.restore}>{label('ui.admin.deletions.restore')}</button>
            </li>
          ))}
        </ul>
      ) : null}
      {form ? (
        <form aria-label={label('ui.admin.deletions.delete')} aria-describedby="api-deletions-intro" noValidate onSubmit={form.submit}>
          <label>
            {label('ui.admin.deletions.field.api')}
            <select ref={nodeOf('api')} value={form.api} onChange={event => form.choose(event.target.value)}>
              <option value="">{label('ui.admin.deletions.field.choose')}</option>
              {form.apis.map(({ value, text }) => <option key={value} value={value}>{text}</option>)}
            </select>
          </label>
          <button type="submit" className="secondary small" disabled={!form.ready}>{label('ui.admin.deletions.delete')}</button>
          {confirmation ? (
            <fieldset className="confirmation" tabIndex={-1} ref={nodeOf('confirmation')} aria-labelledby="api-deletion-asked" aria-describedby="api-deletion-consequences">
              <p id="api-deletion-asked" className="asked">{confirmation.asked}</p>
              <div id="api-deletion-consequences">{confirmation.consequences.map(one => <p key={one}>{one}</p>)}</div>
              <button type="button" className="primary small" disabled={deciding} onClick={confirmation.confirm}>{confirmation.go}</button>
              <button type="button" className="secondary small" onClick={confirmation.cancel}>{label('ui.admin.spaces.cancel')}</button>
            </fieldset>
          ) : null}
        </form>
      ) : null}
      {journal.length > 0 ? (
        <>
          <h4 id="api-deletions-journal">{label('ui.admin.deletions.journal')}</h4>
          <ul className="journal" aria-labelledby="api-deletions-journal">
            {journal.map(({ key, what, trace }) => <li key={key}>{what} <span className="trace">{trace}</span></li>)}
          </ul>
        </>
      ) : null}
    </section>
  );
};
