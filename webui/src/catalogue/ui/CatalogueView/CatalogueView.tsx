// The catalogue page of the portal (FR-101, FR-102, NFR-01): its header, then each REST API with its team (or « API
// commune », or « propriétaire inconnu »), its version and when Microcks imported it. Read only; every expression is a
// row of the ViewModel.
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

export type CatalogueViewProps = { viewModel: CatalogueViewModel };

export const CatalogueView = ({ viewModel: vm }: CatalogueViewProps) => {
  const { label } = vm;
  return (
    <section id="catalogue" className="catalogue" aria-labelledby="catalogue-title">
      <header className="zone-header">
        <h2 id="catalogue-title">{label('ui.catalogue.title')}</h2>
        <p>{label('ui.catalogue.intro')}</p>
      </header>
      {vm.empty ? <p className="empty">{vm.empty}</p> : null}
      {vm.rows && vm.rows.length > 0 ? (
        <table className="card">
          <thead>
            <tr>
              <th scope="col">{label('ui.catalogue.api')}</th>
              <th scope="col">{label('ui.catalogue.owner')}</th>
              <th scope="col">{label('ui.catalogue.version')}</th>
              <th scope="col">{label('ui.catalogue.importedAt')}</th>
            </tr>
          </thead>
          <tbody>
            {vm.rows.map(row => (
              <tr key={row.key}>
                <th scope="row">{row.name}</th>
                <td className={`owner ${row.kind}`}>{row.owner}</td>
                <td className="version">{row.version}</td>
                <td className="imported">{row.imported}</td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : null}
    </section>
  );
};
