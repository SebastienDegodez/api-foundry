// The panel « Migrer depuis votre poste » of a comparison (FR-505), as the mock-up draws it, dark in both themes: the command
// that lists the calls of the person's .NET code the breaking changes touch, « Copier la commande », what it does and what it
// needs; or why there is no command yet. Named with the versions compared, as the page may hold several comparisons.
import type { MigrationBlock } from '../../application/changes';

export type MigrationPanelProps = {
  // The id of its title, and that of the heading of its comparison.
  id: string;
  comparisonId: string;
  migration: MigrationBlock;
  copied: boolean;
  label: (key: string) => string;
  onCopy: () => void;
};

export const MigrationPanel = ({ id, comparisonId, migration, copied, label, onCopy }: MigrationPanelProps) => (
  <section className="migration" aria-labelledby={`${id} ${comparisonId}`}>
    <h4 id={id}>{label('ui.changes.migration.title')}</h4>
    {migration.command === null ? <p>{migration.waiting}</p> : (
      <>
        <div className="command">
          <p><span aria-hidden="true">$ </span><code>{migration.command}</code></p>
          <button type="button" className="secondary small" onClick={onCopy}>{label('ui.changes.migration.copy')}</button>
        </div>
        <p className="copied" role="status">{copied ? label('ui.changes.migration.copied') : ''}</p>
        <p>{migration.does}</p>
        <p id={`${id}-needs`}>{label('ui.changes.migration.needs')}</p>
        <ul aria-labelledby={`${id}-needs`}>
          <li>
            {migration.client.text} <code>{migration.client.command}</code>
            <p>{migration.client.lock}</p>
          </li>
          <li>{migration.tools}</li>
        </ul>
      </>
    )}
  </section>
);
