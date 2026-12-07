import type { PathPatternsViewModel } from '../usePathPatternsViewModel';

type Correction = NonNullable<NonNullable<PathPatternsViewModel['table']>['rows'][number]['correction']>;

export type PatternCorrectionProps = { label: PathPatternsViewModel['label']; correction: Correction };

// The correction of a pattern, open under its row.
export const PatternCorrection = ({ label, correction }: PatternCorrectionProps) => (
  <tr className="correction">
    <td colSpan={6}>
      <form onSubmit={correction.save}>
        <label htmlFor="corrected-pattern">{correction.label}</label>
        {' '}<input id="corrected-pattern" type="text" spellCheck={false} autoComplete="off"
          value={correction.value} onChange={event => correction.setValue(event.target.value)}
          ref={correction.inputNode} />
        <button type="submit" className="primary small" disabled={correction.saveDisabled}>
          {label('ui.sources.patterns.save')}
        </button>
        {' '}<button type="button" className="secondary small" onClick={correction.cancel}>
          {label('ui.sources.patterns.cancel')}
        </button>
        <p className="hint">{label('ui.sources.patterns.correctHint')}</p>
      </form>
    </td>
  </tr>
);
