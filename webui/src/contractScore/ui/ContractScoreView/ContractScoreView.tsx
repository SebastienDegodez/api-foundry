import './ContractScoreView.css';
import { useRef } from 'react';
import { AudienceChips } from '../AudienceChips/AudienceChips';
import { AudienceMark } from '../AudienceMark/AudienceMark';
import { AudienceTile } from '../AudienceTile/AudienceTile';
import { FamilyItem } from '../FamilyItem/FamilyItem';
import { ScoringNote } from '../ScoringNote/ScoringNote';
import { MoveList } from '../MoveList/MoveList';
import { OverloadPanel } from '../OverloadPanel/OverloadPanel';
import { Chevron } from '../../../shared/Chevron/Chevron';
import type { ContractScoreViewModel } from '../useContractScoreViewModel/useContractScoreViewModel';
import type { ScoringViewModel } from '../useScoringViewModel/useScoringViewModel';

// The points of the contract, for the agents and for the humans side by side, each with its mark and its colour: where it
// stands and what holds its status, what to correct first, what is too heavy for an agent, the points of each family, and why they moved, folded. Everything
// else opens on demand. Above them, whether they are still those of the last contract, when they are not.
export const ContractScoreView = ({ viewModel: { label, score }, scoring }: { viewModel: Pick<ContractScoreViewModel, 'label' | 'score'>; scoring?: ScoringViewModel }) => {
  const note = scoring?.note;
  const section = useRef<HTMLElement>(null);
  // Opens the correction in its family, then gives it the focus.
  const leadTo = (first: { criterion: string; show: () => void } | null) => {
    first?.show();
    requestAnimationFrame(() => section.current?.querySelector<HTMLElement>(`[data-criterion="${first?.criterion}"]`)?.focus());
  };
  if (!score) {
    return note && (
      <section id="contract-score" className="card" aria-labelledby="quality-score">
        <h3 id="quality-score" ref={scoring?.title} tabIndex={-1}>{label('ui.score.title')}</h3>
        <ScoringNote scoring={note} scored={null} />
      </section>
    );
  }
  return (
    <section ref={section} id="contract-score" className="card" aria-labelledby="quality-score">
      <h3 id="quality-score" ref={scoring?.title} tabIndex={-1}>{label('ui.score.title')}</h3>
      {note ? <ScoringNote scoring={note} scored={score.scored} /> : null}
      <ul className="standings" aria-labelledby="quality-score">
        {score.standings.map(standing => <AudienceTile key={standing.audience} standing={standing} />)}
      </ul>
      {score.reasons.map(({ text, audiences }) => (
        <p key={text} className="reason">{audiences.map(one => <AudienceMark key={one.audience} {...one} />)} {text}</p>
      ))}
      {score.first ? (
        <>
          <h4>{label('ui.score.improve')}</h4>
          <button type="button" className="first" onClick={() => leadTo(score.first)}>
            <span>{score.first.text}</span>
            <Chevron />
            <AudienceChips gains={score.first.gains} unlocks={score.first.unlocks} />
          </button>
        </>
      ) : null}
      {score.overloads ? <OverloadPanel label={label} lines={score.overloads} /> : null}
      {score.families.length > 0 ? (
        <>
          <h4 id="quality-families">{label('ui.score.criteria')}</h4>
          <ul className="families" aria-labelledby="quality-families">
            {score.families.map(family => <FamilyItem key={family.family} family={family} />)}
          </ul>
        </>
      ) : null}
      {score.withheld ? <p className="private">{label('ui.score.private')}</p> : null}
      {score.moves ? (
        <details className="history">
          <summary><span id="quality-moves">{label('ui.score.moves')}</span><Chevron /></summary>
          <MoveList labelledBy="quality-moves" lines={score.moves.first} />
          {score.moves.others ? (
            <details className="older">
              <summary id="quality-moves-others">{score.moves.others.text}</summary>
              <MoveList labelledBy="quality-moves-others" lines={score.moves.others.lines} />
            </details>
          ) : null}
        </details>
      ) : null}
      {note ? null : <p className="scored">{score.scored}</p>}
    </section>
  );
};
