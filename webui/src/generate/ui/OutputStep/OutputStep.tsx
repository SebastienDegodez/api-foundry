import type { GenerateViewModel } from '../useGenerateViewModel';

export type OutputStepProps = Pick<GenerateViewModel, 'label' | 'pipelineCommand'>;

// Zone 7: where the result goes, and the same run as a pipeline command.
export const OutputStep = ({ label, pipelineCommand }: OutputStepProps) => (
  <section className="card">
    <h4 id="step-output">{label('ui.generate.step.output')}</h4>
    <p className="option chosen"><span className="dot" aria-hidden="true"></span>{label('ui.generate.output.zip')}</p>
    <p className="hint">{label('ui.generate.output.zip.hint')}</p>
    <p className="option later"><span className="ring" aria-hidden="true"></span>{label('ui.generate.output.pullRequest')}</p>
    <p className="hint">{label('ui.generate.output.pullRequest.hint')}</p>
    <p className="caption">{label('ui.generate.pipeline')}</p>
    <pre className="command">{pipelineCommand}</pre>
  </section>
);
