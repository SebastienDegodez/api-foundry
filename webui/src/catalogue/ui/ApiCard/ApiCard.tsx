// The card of one API in the catalogue of the portal: its name and its protocol; what its contract says of it, on two lines
// at most and whole on hover, none when it says nothing (EP-001-S18); its owner and its version, or « sans contrat » (EP-001-S15). The whole
// card opens the page of the API, where its other facts are. One alert only: « changement cassant » while a version proposed
// of it breaks a consumer (EP-001-S21), which opens its « Changements ».
import { useId } from 'react';
import type { ApiEntry, CatalogueRow } from '../../application/catalogue';

export type ApiCardProps = {
  row: CatalogueRow;
  label: (key: string, ...parameters: unknown[]) => string;
  onOpen: (page: ApiEntry, api: string) => void;
};

export const ApiCard = ({ row, label, onOpen }: ApiCardProps) => {
  const title = useId();
  return (
    <article className="api-card" aria-labelledby={title}>
      <header>
        <h3 id={title}>
          <button type="button" title={row.description ?? label(row.opens === 'proposed' ? 'ui.catalogue.proposal.of' : 'ui.catalogue.page.of', row.name)}
            onClick={() => onOpen(row.opens, row.name)}>{row.name}</button>
        </h3>
        <span className={`protocol ${row.protocolKey}`}>{row.protocol}</span>
      </header>
      {row.description ? <p className="description">{row.description}</p> : null}
      {row.breaking ? (
        <button type="button" className="breaking" title={label('ui.catalogue.changes.of', row.name)} onClick={() => onOpen('changes', row.name)}>
          {row.breaking}
        </button>
      ) : null}
      <p className="meta">
        <span className={`owner ${row.kind}`}>{row.owner}</span>
        {' · '}
        <span className="version">{row.version}</span>
      </p>
    </article>
  );
};
