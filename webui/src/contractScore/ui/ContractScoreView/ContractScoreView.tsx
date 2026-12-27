import './ContractScoreView.css';
import type { ContractScoreViewModel } from '../useContractScoreViewModel/useContractScoreViewModel';

// The points of the contract for the agents and for the humans, side by side, then those of each criterion for the owner
// team, by family. No status yet, and the card says so.
export const ContractScoreView = ({ viewModel: { label, score } }: { viewModel: ContractScoreViewModel }) => {
  if (!score) {
    return null;
  }
  return (
    <section id="contract-score" className="card" aria-labelledby="quality-score">
      <h3 id="quality-score">{label('ui.score.title')}</h3>
      <ul className="totals">
        {score.totals.map(total => (
          <li key={total.key}>
            <span className="points">{total.text}</span>
            <span className="bar" aria-hidden="true"><span className="fill" style={{ width: total.width }} /></span>
          </li>
        ))}
      </ul>
      <p className="scored">{score.scored}</p>
      <p className="building">{label('ui.score.building')}</p>
      {score.families.length === 0 ? <p className="private">{label('ui.score.private')}</p> : (
        <>
          <table aria-label={label('ui.score.criteria')}>
            <thead>
              <tr>
                <th scope="col">{label('ui.score.criterion')}</th>
                <th scope="col">{label('ui.score.criterion.agents')}</th>
                <th scope="col">{label('ui.score.criterion.humans')}</th>
              </tr>
            </thead>
            {score.families.map(family => (
              <tbody key={family.family}>
                <tr>
                  <th scope="rowgroup" colSpan={3} className="family">{family.name}</th>
                </tr>
                {family.criteria.map(line => (
                  <tr key={line.criterion}>
                    <th scope="row">{line.name}</th>
                    <td>{line.agents}</td>
                    <td>{line.humans}</td>
                  </tr>
                ))}
              </tbody>
            ))}
          </table>
          <p className="absent">{label('ui.score.absent')}</p>
        </>
      )}
    </section>
  );
};
