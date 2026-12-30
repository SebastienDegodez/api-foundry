import './ContributionView.css';
import { Chevron } from '../../../shared/Chevron/Chevron';
import type { ContributionViewModel } from '../useContributionViewModel/useContributionViewModel';

// What Foundry and Microcks add to an API, apart from the points of its contract: the total, then the points of each need for
// the owner team, and why the total moved, folded.
export const ContributionView = ({ viewModel: { label, contribution } }: { viewModel: ContributionViewModel }) => {
  if (!contribution) {
    return null;
  }
  return (
    <section id="contribution" className="card" aria-labelledby="quality-contribution">
      <h3 id="quality-contribution">{contribution.title}</h3>
      <p className="possible">{contribution.outOf}{contribution.compared === null ? null : ` ${contribution.compared}`}</p>
      <p className="apart">{label('ui.contribution.apart')}</p>
      {contribution.needs === null ? <p className="private">{label('ui.contribution.private')}</p> : (
        <table aria-label={label('ui.contribution.needs')}>
          <thead>
            <tr>
              <th scope="col">{label('ui.contribution.need')}</th>
              <th scope="col">{label('ui.contribution.points')}</th>
            </tr>
          </thead>
          <tbody>
            {contribution.needs.map(line => (
              <tr key={line.need}>
                <th scope="row">{line.name}</th>
                <td>{line.points}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {contribution.moves.length === 0 ? null : (
        <details className="history">
          <summary><span id="quality-contribution-moves">{label('ui.contribution.moves')}</span><Chevron /></summary>
          <ul aria-labelledby="quality-contribution-moves">
            {contribution.moves.map(({ at, title, short, needs }) => (
              <li key={at}>
                {title} <strong>{short}</strong>
                {needs.map(need => <span key={need} className="moved">{need}</span>)}
              </li>
            ))}
          </ul>
        </details>
      )}
    </section>
  );
};
