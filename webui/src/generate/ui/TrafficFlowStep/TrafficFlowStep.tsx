import type { GenerateViewModel } from '../useGenerateViewModel';

export type TrafficFlowStepProps = Pick<GenerateViewModel, 'label'> & {
  traffic: Pick<GenerateViewModel['traffic'], 'flow' | 'flows' | 'noFlow' | 'selectFlow'>;
};

// The flow without contract whose traffic is consolidated into a contract (E2.4).
export const TrafficFlowStep = ({ label, traffic }: TrafficFlowStepProps) => (
  <section className="card">
    <h4>{label('ui.trafficContract.step.flow')}</h4>
    <label htmlFor="traffic-flow">{label('ui.trafficContract.flow')}</label>
    {' '}<select className="foundry-select" id="traffic-flow" value={traffic.flow} onChange={event => traffic.selectFlow(event.target.value)}>
      <option value="">{label('ui.trafficContract.chooseFlow')}</option>
      {traffic.flows.map(name => <option key={name} value={name}>{name}</option>)}
    </select>
    {traffic.noFlow ? <p id="traffic-no-flow" className="status">{label('ui.trafficContract.noFlow')}</p> : null}
    <p className="zone-hint">{label('ui.trafficContract.hint')}</p>
  </section>
);
