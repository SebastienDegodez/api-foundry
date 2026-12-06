import type { PreviewViewModel } from '../usePreviewViewModel';

export type PreviewChipsProps = {
  label: PreviewViewModel['label'];
  chips: PreviewViewModel['chips'];
  target: PreviewViewModel['target'];
};

// Who proposed the change, then the repository and base branch the pull request goes to, when one is reached.
export const PreviewChips = ({ label, chips, target }: PreviewChipsProps) => (
  <>
    <div className="chips">
      <span className="chip">{label('ui.preview.proposedBy')} <code>{chips.proposedBy}</code></span>
      {' '}{chips.noAi ? <span className="chip">{label('ui.preview.noAi')}</span> : null}
      <span className="chip decision">{label('ui.preview.decision')}</span>
    </div>
    {target ? (
      <div className="chips target">
        <label className="chip" htmlFor="pull-request-target">
          {label('ui.preview.target')}
          {' '}<select className="foundry-select" id="pull-request-target" value={target.value} onChange={event => target.choose(event.target.value)} disabled={target.disabled}>
            {target.options.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
          </select>
        </label>
        {' '}<label className="chip" htmlFor="pull-request-base">
          {label('ui.preview.base')}
          {' '}<input id="pull-request-base" type="text" value={target.base} size={8} disabled={target.disabled}
            onChange={event => target.setBase(event.target.value)} />
        </label>
        {' '}{target.branch ? <span className="chip branch">{label('ui.preview.branch')} <code>{target.branch}</code></span> : null}
      </div>
    ) : null}
  </>
);
