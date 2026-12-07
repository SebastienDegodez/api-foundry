import type { ContractTraffic as ContractTrafficModel, OverviewViewModel } from '../useOverviewViewModel';
import { ContractTraffic } from './ContractTraffic/ContractTraffic';

export type ContractTrafficZoneProps = {
  traffic: ContractTrafficModel | null;
  mode: string | null;
  label: OverviewViewModel['label'];
};

// Zone 6: the coverage of the contracts (compact), or its empty table while no traffic was read, under the mode that
// follows the divergences up.
export const ContractTrafficZone = ({ traffic, mode, label }: ContractTrafficZoneProps) => (
  <section className="zone panel contract-traffic" aria-labelledby="contract-traffic-title">
    <div className="heading">
      <h3 id="contract-traffic-title">{label('ui.overview.contractVsTraffic')}</h3>
      {mode && <p id="divergence-mode" className="mode">{mode}</p>}
    </div>
    {traffic ? (
      <ContractTraffic traffic={traffic} label={label} />
    ) : (
      <table>
        <thead>
          <tr>
            <th scope="col">{label('ui.overview.column.api')}</th>
            <th scope="col">{label('ui.overview.column.operation')}</th>
            <th scope="col">{label('ui.overview.column.finding')}</th>
            <th scope="col">{label('ui.overview.column.impact')}</th>
          </tr>
        </thead>
        <tbody>
          <tr><td colSpan={4} className="empty">{label('ui.overview.contractVsTraffic.none')}</td></tr>
        </tbody>
      </table>
    )}
  </section>
);
