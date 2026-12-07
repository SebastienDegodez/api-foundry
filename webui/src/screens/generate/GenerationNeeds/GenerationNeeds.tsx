import type { GenerateViewModel } from '../useGenerateViewModel';

export type GenerationNeedsProps = Pick<GenerateViewModel, 'label' | 'needs'>;

// Zone 2: what each kind of result needs, and where it goes.
export const GenerationNeeds = ({ label, needs }: GenerationNeedsProps) => (
  <section id="generation-needs" className="card zone" aria-labelledby="generation-needs-title">
    <h3 id="generation-needs-title">{label('ui.generate.needs')}</h3>
    <div className="table-scroll">
      <table className="zone-table">
        <thead>
          <tr>
            <th scope="col">{label('ui.generate.needs.result')}</th>
            <th scope="col">{label('ui.generate.needs.contract')}</th>
            <th scope="col">{label('ui.generate.needs.gherkin')}</th>
            <th scope="col">{label('ui.generate.needs.traffic')}</th>
            <th scope="col">{label('ui.generate.needs.ai')}</th>
            <th scope="col">{label('ui.generate.needs.where')}</th>
          </tr>
        </thead>
        <tbody>
          {needs.map(need => (
            <tr key={need.key} data-result={need.key}>
              <td>{need.result}</td>
              {need.cells.map((cell, index) => <td key={index}>{cell}</td>)}
              <td>{need.goes}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  </section>
);
