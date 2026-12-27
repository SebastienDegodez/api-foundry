import './ContractScoreView.css';
import { useRef } from 'react';
import { FamilyItem } from '../FamilyItem/FamilyItem';
import { MoveList } from '../MoveList/MoveList';
import { StartList } from '../StartList/StartList';
import type { ContractScoreViewModel } from '../useContractScoreViewModel/useContractScoreViewModel';

// The points of the contract for the agents and for the humans, side by side, then, for the owner team, where to start and
// the detail by family, whose criteria open, and why the points moved, for everyone. Each total gives its status, until when
// it is kept while it is to confirm, and why it is not better when a limit of the grid keeps it lower.
export const ContractScoreView = ({ viewModel: { label, score } }: { viewModel: ContractScoreViewModel }) => {
  const section = useRef<HTMLElement>(null);
  // Leads to a criterion of the detail, once it is open.
  const leadTo = (criterion: string) => {
    const shown = section.current?.querySelector<HTMLElement>(`[data-criterion="${criterion}"]`);
    requestAnimationFrame(() => shown?.focus());
  };
  if (!score) {
    return null;
  }
  return (
    <section ref={section} id="contract-score" className="card" aria-labelledby="quality-score">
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
      {score.start.length > 0 ? (
        <>
          <h4 id="quality-start">{label('ui.score.improve')}</h4>
          <StartList labelledBy="quality-start" lines={score.start} onShown={leadTo} />
        </>
      ) : null}
      {score.families.length === 0 ? <p className="private">{label('ui.score.private')}</p> : (
        <>
          <h4>{label('ui.score.criteria')}</h4>
          {score.families.map(family => <FamilyItem key={family.family} label={label} family={family} />)}
          <p className="absent">{label('ui.score.absent')}</p>
        </>
      )}
      {score.moves ? (
        <>
          <h4 id="quality-moves">{label('ui.score.moves')}</h4>
          <MoveList labelledBy="quality-moves" lines={score.moves.first} />
          {score.moves.others ? (
            <details className="older">
              <summary id="quality-moves-others">{score.moves.others.text}</summary>
              <MoveList labelledBy="quality-moves-others" lines={score.moves.others.lines} />
            </details>
          ) : null}
        </>
      ) : null}
    </section>
  );
};
