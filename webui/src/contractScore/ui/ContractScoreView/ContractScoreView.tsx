import './ContractScoreView.css';
import { ImprovementList } from '../ImprovementList/ImprovementList';
import { MoveList } from '../MoveList/MoveList';
import type { ContractScoreViewModel } from '../useContractScoreViewModel/useContractScoreViewModel';

// The points of the contract for the agents and for the humans, side by side, then, for the owner team, how to earn
// more, why the points moved, for everyone, and the points of each criterion, by family. Each total gives its status, until when it is
// kept while it is to confirm, and why it is not better when a limit of the grid keeps it lower.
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
            <strong className="status">{total.status}</strong>
            <span className="bar" aria-hidden="true"><span className="fill" style={{ width: total.width }} /></span>
            {total.grace ? <span className="grace">{total.grace}</span> : null}
            {total.limits.map(reason => <span key={reason} className="limit">{reason}</span>)}
          </li>
        ))}
      </ul>
      <p className="scored">{score.scored}</p>
      {score.improvements ? (
        <>
          <h4 id="quality-improve">{label('ui.score.improve')}</h4>
          <ImprovementList labelledBy="quality-improve" lines={score.improvements.first} />
          {score.improvements.others ? (
            <details>
              <summary id="quality-improve-others">{score.improvements.others.text}</summary>
              <ImprovementList labelledBy="quality-improve-others" lines={score.improvements.others.lines} />
            </details>
          ) : null}
        </>
      ) : null}
      {score.moves ? (
        <>
          <h4 id="quality-moves">{label('ui.score.moves')}</h4>
          <MoveList labelledBy="quality-moves" lines={score.moves.first} />
          {score.moves.others ? (
            <details>
              <summary id="quality-moves-others">{score.moves.others.text}</summary>
              <MoveList labelledBy="quality-moves-others" lines={score.moves.others.lines} />
            </details>
          ) : null}
        </>
      ) : null}
      {score.families.length > 0 && (score.improvements || score.moves) ? <h4>{label('ui.score.criteria')}</h4> : null}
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
