// The panel « Migrer depuis votre poste » of a comparison (FR-505), as the mock-up draws it, dark in both themes: the command
// that lists the calls of the person's .NET code the breaking changes touch, « Copier la commande », what it does, its variant
// that writes the fixes, the shape of the result and what it needs; or why there is no command yet. Named with the versions compared, as the page may hold several comparisons.
import type { MigrationBlock, MigrationCopy } from '../../application/changes';

export type MigrationPanelProps = {
  // The id of its title, and that of the heading of its comparison.
  id: string;
  comparisonId: string;
  migration: MigrationBlock;
  copied: MigrationCopy | null;
  label: (key: string) => string;
  onCopy: (which: MigrationCopy) => void;
};

const COPIED = { list: 'ui.changes.migration.copied', apply: 'ui.changes.migration.apply.copied' };

export const MigrationPanel = ({ id, comparisonId, migration, copied, label, onCopy }: MigrationPanelProps) => (
  <section className="migration" aria-labelledby={`${id} ${comparisonId}`}>
    <h4 id={id}>{label('ui.changes.migration.title')}</h4>
    {migration.command === null ? <p>{migration.waiting}</p> : (
      <>
        <div className="command">
          <p><span aria-hidden="true">$ </span><code>{migration.command}</code></p>
          <button type="button" className="secondary small" onClick={() => onCopy('list')}>{label('ui.changes.migration.copy')}</button>
        </div>
        <p>{migration.does}</p>
        <figure aria-labelledby={`${id}-result`}>
          <figcaption id={`${id}-result`}>{label('ui.changes.migration.result')}</figcaption>
          <pre><code>{migration.result}</code></pre>
        </figure>
        <p>{migration.apply.does}</p>
        <div className="command">
          <p><span aria-hidden="true">$ </span><code>{migration.apply.command}</code></p>
          <button type="button" className="secondary small" onClick={() => onCopy('apply')}>{label('ui.changes.migration.apply.copy')}</button>
        </div>
        <p className="copied" role="status">{copied ? label(COPIED[copied]) : ''}</p>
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
