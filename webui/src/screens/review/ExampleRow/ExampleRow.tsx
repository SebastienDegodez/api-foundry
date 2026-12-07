import type { ItemRow, ReviewViewModel } from '../useReviewViewModel';
import { Breakable } from './Breakable/Breakable';
import { ExampleEditor } from './ExampleEditor/ExampleEditor';
import { ItemDecision } from './ItemDecision/ItemDecision';
import { ItemScore } from './ItemScore/ItemScore';
import { RejectForm } from './RejectForm/RejectForm';

export type ExampleRowProps = { row: ItemRow; label: ReviewViewModel['label'] };

// An example of the proposal: its technique, value origins, trace, score and decision, then its editor or rejection form.
export const ExampleRow = ({ row, label }: ExampleRowProps) => (
  <li id={row.key} className={`row item ${row.decision}${row.selected ? ' selected' : ''}${row.ai ? ' ai' : ''}`}>
    <div className="example">
      <span className="number">#{row.number}</span>
      {' '}<code className="operation"><Breakable parts={row.operationParts} /></code>
      {' '}<button type="button" className="item-name" aria-pressed={row.selected} onClick={row.select}>{row.itemName}</button>
      {' '}{row.ai ? <span className="ai-generated">{label('ui.review.aiGenerated')}</span> : null}
      {' '}{row.outside ? <span className="outside">⚠ {row.outside}</span> : null}
    </div>
    <div className="technique-cell">
      <span className="technique">{row.technique}</span>
      {' '}{row.subtitle ? <span className="class-subtitle">{row.subtitle}</span> : null}
      {' '}{row.algorithm ? <code className="algorithm">{row.algorithm}</code> : null}
    </div>
    <div className="origins">
      {row.origins.map(origin => <span key={origin.kind} className={`origin origin-${origin.kind}`}>{origin.text}</span>)}
    </div>
    <div className="trace">
      {row.trace.kind === 'scenario' ? <code><Breakable parts={row.trace.parts} /></code>
        : row.trace.kind === 'calls' ? <span className="calls">{row.trace.text}</span>
        : <span aria-hidden="true">{row.trace.text}</span>}
    </div>
    <ItemScore score={row.score} />
    <ItemDecision row={row} label={label} />
    {row.editor ? <ExampleEditor editor={row.editor} label={label} /> : null}
    {row.rejecter ? <RejectForm rejecter={row.rejecter} label={label} /> : null}
  </li>
);
