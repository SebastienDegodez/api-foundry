// The repositories of one team space in the Administration (A2.8): each one, « réglage de l'instance » for those only the settings
// take off, the form that attaches another, with the question asked when other spaces own it, then the journal.
import type { Label } from '../../../shared/kernel/labels';
import type { FocusNode } from '../../../shared/useFocus/useFocus';
import type { SpaceRepositoriesPanel } from '../useSpaceRepositoriesViewModel/useSpaceRepositoriesViewModel';
import './SpaceRepositories.css';

export type SpaceRepositoriesProps = { label: Label; panel: SpaceRepositoriesPanel; nodeOf: (...keys: string[]) => FocusNode };

export const SpaceRepositories = ({ label, panel, nodeOf }: SpaceRepositoriesProps) => {
  const { form, rows, journal } = panel;
  return (
    <section className="space-repositories" aria-labelledby="space-repositories-title">
      <header>
        <h4 id="space-repositories-title" tabIndex={-1} ref={nodeOf('title')}>{panel.title}</h4>
        <button type="button" className="secondary small" aria-describedby="space-repositories-title" onClick={panel.close}>
          {label('ui.admin.spaces.repositories.close')}
        </button>
      </header>
      <p className="hint">{label('ui.admin.spaces.repositories.intro')}</p>
      {panel.empty ? <p className="empty">{panel.empty}</p> : null}
      {panel.orphans ? <p id="space-repositories-orphans" className="hint">{panel.orphans}</p> : null}
      {rows && rows.length > 0 ? (
        <ul className="held" aria-labelledby="space-repositories-title" aria-describedby={panel.orphans ? 'space-repositories-orphans' : undefined}>
          {rows.map(({ key, repository, configured, detach }, index) => (
            <li key={key}>
              <span className="repository"><code id={`space-repository-${index}`}>{repository}</code>{configured ? ` · ${configured}` : null}</span>
              {detach ? (
                <button type="button" className="secondary small" aria-describedby={`space-repository-${index}`} onClick={detach}>
                  {label('ui.admin.spaces.repositories.detach')}
                </button>
              ) : null}
            </li>
          ))}
        </ul>
      ) : null}
      {panel.refusal ? <p className="refusal" role="alert">{panel.refusal}</p> : null}
      <output className="said">{panel.said}</output>
      {rows ? (
        <form aria-labelledby="space-repository-attachment-title" noValidate onSubmit={form.attach}>
          <h5 id="space-repository-attachment-title">{label('ui.admin.spaces.repositories.attach.title')}</h5>
          <label>
            {label('ui.setup.contracts.forge')}
            <select value={form.forge} onChange={event => form.chooseForge(event.target.value)}>
              {form.forges.map(({ value, name }) => <option key={value} value={value}>{name}</option>)}
            </select>
          </label>
          <label>
            {label('ui.admin.spaces.repositories.repository')}
            <input type="text" ref={nodeOf('repository')} value={form.repository} onChange={event => form.type(event.target.value)}
              aria-describedby={`space-repository-hint${form.refusal ? ' space-repository-refusal' : ''}`} aria-invalid={form.refusal ? true : undefined}
              required spellCheck={false} autoCapitalize="none" autoComplete="off" />
          </label>
          <button type="submit" className="primary small" disabled={!form.ready}>{label('ui.admin.spaces.repositories.attach')}</button>
          <p id="space-repository-hint" className="hint">{label('ui.admin.spaces.repositories.hint')}</p>
          {form.refusal ? <p id="space-repository-refusal" className="refusal" role="alert">{form.refusal}</p> : null}
          {form.confirmation ? (
            <div role="group" className="confirmation" tabIndex={-1} ref={nodeOf('confirmation')} aria-labelledby="space-repository-asked"
              aria-describedby="space-repository-consequence">
              <p id="space-repository-asked" className="asked">{form.confirmation.asked}</p>
              <p id="space-repository-consequence">{form.confirmation.consequence}</p>
              <button type="button" className="primary small" onClick={form.confirmation.confirm}>{label('ui.admin.spaces.repositories.confirm')}</button>
              <button type="button" className="secondary small" onClick={form.confirmation.cancel}>{label('ui.admin.spaces.cancel')}</button>
            </div>
          ) : null}
        </form>
      ) : null}
      {journal.length > 0 ? (
        <>
          <h5 id="space-repositories-journal">{label('ui.admin.spaces.repositories.journal')}</h5>
          <ul className="journal" aria-labelledby="space-repositories-journal">
            {journal.map(({ key, what, trace }) => <li key={key}>{what} <span className="trace">{trace}</span></li>)}
          </ul>
        </>
      ) : null}
    </section>
  );
};
