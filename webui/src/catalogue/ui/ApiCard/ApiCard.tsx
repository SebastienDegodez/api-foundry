// The card of one API in the catalogue of the portal, as the mock-up draws it (docs/portal/maquettes/portal-catalogue.png):
// its name, which opens its « Changements » page, and its protocol; under them its description as its contract writes it, on two
// lines at most, none when it writes none (EP-001-S18, FR-102); its owner and version, or « sans contrat » with the
// dated review of its proposed contract, which opens it (EP-001-S15); the status of its contract for the agents and for the
// humans, when it has points, then what Foundry and Microcks add; its dated facts, each after a dot of its tone: its
// contract / traffic divergences and the summary of its audit for a REST API (EP-001-S03, EP-001-S10), its examples reviewed
// and delivered (EP-001-S07), when Microcks imported it; « changement cassant » beside its protocol while a version proposed
// of it breaks a consumer (EP-001-S21); and for a REST API with a contract, its « Opérations » (FR-103). An API no team owns
// says only when Microcks imported it, and its name opens its page: it has no « Changements » to read (A4.2).
import { useId } from 'react';
import type { CatalogueRow } from '../../application/catalogue';

export type ApiCardProps = {
  row: CatalogueRow;
  label: (key: string, ...parameters: unknown[]) => string;
  onChanges: (api: string) => void;
  onOperations: (api: string) => void;
  onProposed: (api: string) => void;
};

export const ApiCard = ({ row, label, onChanges, onOperations, onProposed }: ApiCardProps) => {
  const title = useId();
  const unowned = row.kind === 'common';
  return (
    <article className="api-card" aria-labelledby={title}>
      <header>
        <h3 id={title}>
          <button type="button" title={label(unowned ? 'ui.catalogue.page.of' : 'ui.catalogue.changes.of', row.name)}
            onClick={() => (unowned ? onOperations : onChanges)(row.name)}>{row.name}</button>
        </h3>
        <span className={`protocol ${row.protocolKey}`}>{row.protocol}</span>
        {row.breaking ? <span className="breaking">{row.breaking}</span> : null}
      </header>
      {row.description ? <p className="description" title={row.description}>{row.description}</p> : null}
      <p className="meta">
        <span className={`owner ${row.kind}`}>{row.owner}</span>
        <span className="version">{row.version}</span>
        {row.proposal ? (
          <>
            <span className="without-contract">{row.imported}</span>
            <button type="button" className="proposal" title={label('ui.catalogue.proposal.of', row.name)} onClick={() => onProposed(row.name)}>
              {row.proposal}
            </button>
          </>
        ) : null}
      </p>
      {row.scores.length === 0 ? null : (
        <ul className="scores" aria-label={label('ui.catalogue.scores.of', row.name)}>
          {row.scores.map(score => (
            <li key={score.audience}><span className="audience">{score.name}</span> <strong>{score.status}</strong></li>
          ))}
          {row.contribution ? <li className="audience">{row.contribution}</li> : null}
        </ul>
      )}
      <ul className="facts">
        {row.divergences === null ? null : <li className={`divergences ${row.divergencesTone}`}>{row.divergences}</li>}
        {row.examples === null ? null : <li className={`examples ${row.examplesTone}`}>{row.examples}</li>}
        {row.audit === null ? null : <li className={`audit ${row.auditTone}${row.auditFailed ? ' failed' : ''}`}>{row.audit}</li>}
        {row.proposal ? null : <li className="imported">{row.imported}</li>}
      </ul>
      {row.operations ? (
        <footer>
          <button type="button" className="secondary small operations" title={label('ui.catalogue.operations.of', row.name)} onClick={() => onOperations(row.name)}>
            {label('ui.catalogue.operations')}
          </button>
        </footer>
      ) : null}
    </article>
  );
};
