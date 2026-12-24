// The « Calendrier » panel of an API (EP-003-S10, NFR-03), under its « Changements » page: « v3.0.0 disponible sur le mock
// depuis le … » or « pas encore disponible sur le mock », « v2.4.1 servie jusqu'au … » with « modifiée le … par … », and
// « vérifié le … à … », « ancienne » once stale; « 2 / 5 équipes migrées », and for the owner team the teams remaining and
// those subscribed without traffic; for the owner team only, the day to fix or move and « Enregistrer la date ».
// Every expression is a field of the ViewModel.
import type { ApiCalendarViewModel } from '../useApiCalendarViewModel/useApiCalendarViewModel';

export type ApiCalendarViewProps = { viewModel: ApiCalendarViewModel };

export const ApiCalendarView = ({ viewModel: vm }: ApiCalendarViewProps) => {
  const { lines, form, label } = vm;
  if (!vm.shown || lines === null) {
    return null;
  }
  return (
    <section id="api-calendar" aria-labelledby="api-calendar-title">
      <h2 id="api-calendar-title">{label('ui.calendar.title')}</h2>
      {lines.verified ? (
        <p className="verified">
          {lines.verified}
          {lines.stale ? <> · <span className="stale">{lines.stale}</span></> : null}
        </p>
      ) : null}
      <dl>
        <div className={lines.available ? 'availability available' : 'availability'}>
          <dt>{label('ui.calendar.newVersion')}</dt>
          <dd>{lines.availability}</dd>
        </div>
        <div className="service-end">
          <dt>{label('ui.calendar.oldVersion')}</dt>
          <dd>
            {lines.serviceEnd}
            {lines.changed ? <span className="changed">{lines.changed}</span> : null}
          </dd>
        </div>
      </dl>
      {vm.migrations ? (
        <div id="api-calendar-migrations" className="migrations">
          <h3>{label('ui.calendar.migrations.title')}</h3>
          <p className="migrated">{vm.migrations.count}</p>
          {vm.migrations.remaining && vm.migrations.remaining.length > 0 ? (
            <>
              <h4 id="api-calendar-remaining">{label('ui.calendar.migrations.remaining')}</h4>
              <ul aria-labelledby="api-calendar-remaining">
                {vm.migrations.remaining.map(team => (
                  <li key={team.team}>
                    <span className="team">{team.team}</span>
                    {team.services.map(service => <span key={service} className="service">{service}</span>)}
                  </li>
                ))}
              </ul>
            </>
          ) : null}
          {vm.migrations.silent.map(silent => <p key={silent} className="silent">{silent}</p>)}
        </div>
      ) : null}
      {form ? (
        <form className="announce" onSubmit={event => { event.preventDefault(); vm.save(); }}>
          <label htmlFor="api-calendar-day">{label('ui.calendar.date')}</label>
          <input id="api-calendar-day" type="date" value={form.day} min={form.min} disabled={form.busy || form.missingRight !== null}
            aria-describedby={form.missingRight ? 'api-calendar-missing-right' : undefined}
            onChange={event => vm.edit(event.target.value)} />
          <button type="submit" className="primary small" disabled={!form.canSave}
            aria-describedby={form.missingRight ? 'api-calendar-missing-right' : undefined}>{label('ui.calendar.save')}</button>
          {form.missingRight ? <p id="api-calendar-missing-right" className="missing-right">{form.missingRight}</p> : null}
          <p className="owner">{form.owner}</p>
        </form>
      ) : null}
    </section>
  );
};
