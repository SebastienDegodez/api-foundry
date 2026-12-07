import type { DivergencesViewModel } from '../useDivergencesViewModel';

export type FieldDifferencesProps = {
  label: DivergencesViewModel['label'];
  differences: NonNullable<DivergencesViewModel['detail']>['differences'];
};

// The field-level differences of the operation: the contract and the traffic side by side, with impact, level, rule and
// follow-up.
export const FieldDifferences = ({ label, differences }: FieldDifferencesProps) => (
  <section id="field-level-differences" className="card" aria-labelledby="field-level-differences-title">
    <h3 id="field-level-differences-title">{label('ui.divergence.differences')}</h3>
    <p className="intro">{label('ui.divergence.differences.intro')}</p>
    <div className="scroll">
      <table id="field-differences">
        <thead>
          <tr>
            <th scope="col">{label('ui.divergence.field')}</th>
            <th scope="col">{label('ui.divergence.contract')}</th>
            <th scope="col">{label('ui.divergence.traffic')}</th>
            <th scope="col">{label('ui.divergences.impact')}</th>
            <th scope="col">{label('ui.divergences.level')}</th>
            <th scope="col">{label('ui.divergence.rule')}</th>
            <th scope="col">{label('ui.followUp.column')}</th>
          </tr>
        </thead>
        <tbody>
          {differences.map(difference => (
            <tr key={difference.key} className={difference.impact.kind}>
              <td><code className="field">{difference.place}</code></td>
              <td className="declared">{difference.declared}</td>
              <td className="observed">{difference.observed}</td>
              <td className={`impact ${difference.impact.kind}`}>{difference.impact.text}</td>
              <td className={`level ${difference.level.kind}`}>{difference.level.text}</td>
              <td><code className="rule">{difference.rule}</code></td>
              <td className="follow-up">{difference.followUp}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  </section>
);
