import { FilePicker } from '../../../shared/FilePicker/FilePicker';
import type { GenerateViewModel } from '../useGenerateViewModel';

export type ContractStepProps = Pick<GenerateViewModel, 'label' | 'contract'>;

// Zone 4: the contract, from a file or among the APIs of Microcks listed by ownership, and what it holds.
export const ContractStep = ({ label, contract }: ContractStepProps) => (
  <section className="card">
    <h4 id="step-contract">{label('ui.generate.step.contract')}</h4>
    <label htmlFor="contract">{label('ui.contract')}</label>
    {' '}<FilePicker id="contract" key={contract.fileInputKey} accept=".yaml,.yml,.json,.graphql,.graphqls,.gql,.proto"
      chooseText={label('ui.sources.har.choose')} noneText={label('ui.sources.har.none')}
      onChoose={files => contract.loadFile(files[0] ?? null)} />
    <label htmlFor="microcks-filter">{label('ui.ownership.filter')}</label>
    {' '}<select className="foundry-select" id="microcks-filter" value={contract.filter} onChange={event => contract.chooseFilter(event.target.value)}>
      {contract.filters.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
    </select>
    {' '}<label htmlFor="microcks-api">{label('ui.microcks.api')}</label>
    {' '}<select className="foundry-select" id="microcks-api" value={contract.chosenIndex} onChange={event => contract.chooseApi(event.target.value)}>
      <option value="">{label('ui.microcks.choose')}</option>
      {contract.apis.map(option => <option key={option.text} value={option.value}>{option.text}</option>)}
    </select>
    {contract.noneShown ? <p id="microcks-empty" className="status">{label('ui.ownership.none')}</p> : null}
    {contract.ownership ? (
      <p id="api-ownership" className={`ownership ${contract.ownership.tone}`} role="note">
        {contract.ownership.title}
      </p>
    ) : null}
    <p id="microcks-status" className="status" role="status">{contract.microcksStatus}</p>
    <p id="overview" className="overview" role="status">{contract.overview}</p>
    {contract.origin ? <p id="events-origin" className="events-origin" role="note">{contract.origin}</p> : null}
  </section>
);
