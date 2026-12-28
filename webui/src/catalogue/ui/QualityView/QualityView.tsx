// « Qualité », a page of the portal (FR-102, FR-104, NFR-03): the date of the last verification, what Foundry counted over the
// whole catalogue, then a table that compares the APIs, each opening the tab « Qualité » of its page, where the audit and the divergences are dated.
import type { QualityOrder } from '../../application/quality';
import type { QualityViewModel } from '../useQualityViewModel/useQualityViewModel';

export type QualityViewProps = { viewModel: QualityViewModel };

const COLUMNS = ['agents', 'humans', 'divergences', 'examples', 'audit'] as const;

export const QualityView = ({ viewModel: vm }: QualityViewProps) => {
  const { label } = vm;
  return (
    <section id="quality" className="quality-page" aria-labelledby="quality-title">
      <header>
        <h2 id="quality-title">{label('ui.quality.title')}</h2>
        {vm.verification ? (
          <p className={vm.stale ? 'verified stale' : 'verified'}>
            <time dateTime={vm.verifiedAt ?? undefined} title={vm.verifiedOn ?? undefined}>{vm.verification}</time>
          </p>
        ) : null}
      </header>
      {vm.reliability ? (
        <dl id="quality-reliability">
          {vm.reliability.map(line => <div key={line.key}><dt>{line.label}</dt><dd>{line.value}</dd></div>)}
        </dl>
      ) : null}
      {vm.empty ? <p className="empty">{vm.empty}</p> : null}
      {vm.rows && vm.rows.length > 0 ? (
        <>
          <label className="sort">
            {label('ui.catalogue.sort')}
            <select value={vm.order} onChange={event => vm.chooseOrder(event.currentTarget.value as QualityOrder)}>
              {vm.orders.map(order => <option key={order.value} value={order.value}>{order.label}</option>)}
            </select>
          </label>
          <div className="scroll">
            <table id="quality-apis" aria-labelledby="quality-title">
              <thead>
                <tr>
                  <th scope="col">{label('ui.catalogue.api')}</th>
                  {COLUMNS.map(column => <th key={column} scope="col">{label(`ui.quality.column.${column}`)}</th>)}
                </tr>
              </thead>
              <tbody>
                {vm.rows.map(row => (
                  <tr key={row.key}>
                    <th scope="row"><button type="button" title={label('ui.quality.of', row.name)} onClick={() => vm.openQuality(row.name)}>{row.name}</button></th>
                    {COLUMNS.map(column => <td key={column}>{row[column] ?? '–'}</td>)}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      ) : null}
    </section>
  );
};
