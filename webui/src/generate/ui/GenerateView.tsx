import { ChangeButton } from '../../shared/ChangeButton/ChangeButton';
import { OfOneApi } from '../../shared/OfOneApi/OfOneApi';
import { ContractStep } from './ContractStep/ContractStep';
import { GenerationNeeds } from './GenerationNeeds/GenerationNeeds';
import { KindChoice } from './KindChoice/KindChoice';
import { OutputStep } from './OutputStep/OutputStep';
import { ProtocolsTable } from './ProtocolsTable/ProtocolsTable';
import { ScenariosStep } from './ScenariosStep/ScenariosStep';
import { SettingsHeading } from './SettingsHeading/SettingsHeading';
import { TechniquesStep } from './TechniquesStep/TechniquesStep';
import { TrafficContractPreview } from './TrafficContractPreview/TrafficContractPreview';
import { TrafficFlowStep } from './TrafficFlowStep/TrafficFlowStep';
import type { GenerateViewModel } from './useGenerateViewModel';

export type GenerateViewProps = { viewModel: GenerateViewModel };

const KINDS = [
  { value: 'contract-examples', title: 'ui.generate.contractExamples' },
  { value: 'traffic-contract', title: 'ui.generate.trafficContract' }
];

// The Generate screen (PRD §19, Générer): markup only, everything it shows comes ready from the ViewModel.
export const GenerateView = ({ viewModel }: GenerateViewProps) => {
  const { label, kind, needs, protocols, turnProtocolPage, traffic, actions, contract, scenarios, techniques } = viewModel;
  return (
    <section className="generate" aria-labelledby="generate-heading">
      <header className="intro">
        <h2 id="generate-heading">{label('ui.generate.heading')}</h2>
        <p>{label('ui.generate.intro')}</p>
      </header>

      <div className="kinds" role="radiogroup" aria-label={label('ui.generate.kinds')}>
        {KINDS.map(entry => (
          <KindChoice key={entry.value} label={label} value={entry.value} title={entry.title}
            selected={kind === entry.value} onChoose={viewModel.chooseKind} />
        ))}
      </div>

      <GenerationNeeds label={label} needs={needs} />

      <ProtocolsTable label={label} protocols={protocols} turnProtocolPage={turnProtocolPage} />

      {kind === 'traffic-contract' ? (
        <>
          <SettingsHeading title={label('ui.trafficContract.settings')}>
            <button id="traffic-preview" type="button" className="secondary" disabled={traffic.previewDisabled}
              onClick={traffic.previewContract}>
              {label('ui.trafficContract.preview')}
            </button>
            {traffic.download ? (
              <a id="traffic-download" className="primary" data-download href={traffic.download}>
                {label('ui.trafficContract.download')}
              </a>
            ) : null}
          </SettingsHeading>

          <TrafficFlowStep label={label} traffic={traffic} />

          {traffic.preview ? <TrafficContractPreview label={label} preview={traffic.preview} /> : null}
        </>
      ) : (
        <>
          <SettingsHeading title={label('ui.generate.settings')}>
            <OfOneApi api={actions.api}>
              <ChangeButton id="regenerate-ai" className="secondary" disabled={actions.regenerateDisabled}
                title={actions.regenerateTitle} onClick={actions.regenerate}>
                {label('ui.generate.regenerateAi')}
              </ChangeButton>
              {' '}<ChangeButton id="generate" className="primary" disabled={actions.generateDisabled}
                title={actions.generateTitle} onClick={actions.generate}>
                {label('ui.generate')}
              </ChangeButton>
            </OfOneApi>
          </SettingsHeading>

          <div className="steps">
            <ContractStep label={label} contract={contract} />
            <ScenariosStep label={label} scenarios={scenarios} />
            <TechniquesStep label={label} techniques={techniques} />
            <OutputStep label={label} pipelineCommand={viewModel.pipelineCommand} />
          </div>
        </>
      )}
    </section>
  );
};
