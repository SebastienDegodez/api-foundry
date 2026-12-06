import type { ContextViewModel } from '../useContextViewModel';
import { ValuesTable } from './ValuesTable/ValuesTable';

export type MemoryCardProps = {
  label: ContextViewModel['label'];
  memory: NonNullable<ContextViewModel['zones']>['memory'];
};

// The memory of the team and the values seen in its traffic, each promoted by a pull request or discarded.
export const MemoryCard = ({ label, memory }: MemoryCardProps) => (
  <section id="memory" className="card" aria-labelledby="memory-heading">
    <h3 id="memory-heading">{label('ui.context.memory')}</h3>
    <span className="hybrid">{label('ui.context.memory.hybrid')}</span>
    <p className="hint">{label('ui.context.memory.intro')}</p>
    {memory.learned ? (
      <>
        {memory.learned.rows.length ? (
          <ValuesTable label={label} id="memory-values" labelledBy="memory-heading" valueHeading={label('ui.context.memory.value')}
            rows={memory.learned.rows} />
        ) : (
          <p className="hint">{memory.learned.none}</p>
        )}
        {memory.learned.promoted ? <p className="hint promoted">{memory.learned.promoted}</p> : null}
      </>
    ) : null}
    {memory.traffic ? (
      <>
        <h4 id="traffic-heading">{label('ui.context.traffic')}</h4>
        {memory.traffic.rows.length ? (
          <ValuesTable label={label} id="traffic-values" labelledBy="traffic-heading" valueHeading={label('ui.context.traffic.value')}
            dictionaryHeading={label('ui.context.traffic.dictionary')} rows={memory.traffic.rows} />
        ) : (
          <p className="hint">{memory.traffic.none}</p>
        )}
      </>
    ) : null}
    {memory.note ? <p className="noted" role="status">{memory.note}</p> : null}
    {memory.refused ? <p className="refused" role="alert">{memory.refused}</p> : null}
  </section>
);
