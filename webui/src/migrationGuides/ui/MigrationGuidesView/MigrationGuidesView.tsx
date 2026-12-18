// The migration guides of an API (FR-304, FR-410, NFR-02), under its « Changements » page: one card per breaking change,
// its operation, the change and the verdict of diff.classifier v1, « proposé par Foundry, rédigé sans IA », the verified
// example its calls are drawn from, the call before and the call after in C#; for the owner team, the explanation to
// correct and « Accepter et publier » or « Rejeter »; once reviewed, the explanation accepted and « relu par … le … », or
// « guide de migration non publié ». Every expression is a field of the ViewModel.
import type { MigrationGuidesViewModel } from '../useMigrationGuidesViewModel/useMigrationGuidesViewModel';

export type MigrationGuidesViewProps = { viewModel: MigrationGuidesViewModel };

export const MigrationGuidesView = ({ viewModel: vm }: MigrationGuidesViewProps) => {
  if (!vm.shown) {
    return null;
  }
  const { label } = vm;
  return (
    <section id="migration-guides" aria-labelledby="migration-guides-title">
      <h2 id="migration-guides-title">{vm.title}</h2>
      {vm.intro ? <p className="intro">{vm.intro}</p> : null}
      {vm.guides.map(guide => (
        <article key={guide.id} className="guide" aria-label={`${guide.operation} · ${guide.change}`}>
          <header>
            <h3>
              {guide.operation}
              {guide.path ? <code>{guide.path}</code> : null}
            </h3>
            <p className="versions">{guide.versions}</p>
            <p className="change">
              {guide.change} <span className="verdict">{guide.verdict}</span>
            </p>
            <p className="origin">{guide.origin}</p>
          </header>
          <p className="example">{guide.example}</p>
          {guide.before || guide.after ? (
            <div className="calls">
              {guide.before ? (
                <figure>
                  <figcaption>{guide.before.title}</figcaption>
                  <pre><code>{guide.before.code}</code></pre>
                </figure>
              ) : null}
              {guide.after ? (
                <figure>
                  <figcaption>{guide.after.title}</figcaption>
                  <pre><code>{guide.after.code}</code></pre>
                </figure>
              ) : null}
            </div>
          ) : null}
          {guide.removed ? <p className="removed">{guide.removed}</p> : null}
          {guide.draft !== null ? (
            <div className="decision">
              <label htmlFor={`explanation-${guide.id}`}>{label('ui.migrationGuides.explanation')}</label>
              <textarea id={`explanation-${guide.id}`} rows={3} value={guide.draft} disabled={guide.busy}
                onChange={event => vm.edit(guide.id, event.target.value)} />
              <div className="actions">
                <button type="button" className="primary small" disabled={!guide.canAccept} onClick={() => vm.accept(guide.id)}>
                  {label('ui.migrationGuides.accept')}
                </button>
                <button type="button" className="secondary small" disabled={guide.busy} onClick={() => vm.reject(guide.id)}>
                  {label('ui.migrationGuides.reject')}
                </button>
              </div>
            </div>
          ) : null}
          {guide.explanation ? <p className="explanation">{guide.explanation}</p> : null}
          {guide.reviewed ? (
            <p className={`review ${guide.state}`}>
              {guide.reviewed}
              {guide.publication ? <span className="publication"> · {guide.publication}</span> : null}
            </p>
          ) : null}
        </article>
      ))}
    </section>
  );
};
