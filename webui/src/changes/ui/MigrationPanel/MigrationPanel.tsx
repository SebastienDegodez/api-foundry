// The panel « Migrer depuis votre poste » of a comparison (FR-505), as the mock-up draws it, dark in both themes: the command
// that lists the calls of the person's .NET code the breaking changes touch, « Copier la commande », what it does, its variant
// that writes the fixes, the shape of the result and what it needs; or why there is no command yet. Named with the versions compared, as the page may hold several comparisons.
import type { MigrationBlock, MigrationCopy } from '../../application/changes';
import { CommandToCopy } from '../CommandToCopy/CommandToCopy';

export type MigrationPanelProps = {
  // The id of its title, and that of the heading of its comparison.
  id: string;
  comparisonId: string;
  migration: MigrationBlock;
  copied: MigrationCopy | null;
  label: (key: string) => string;
  onCopy: (which: MigrationCopy) => void;
};

export const MigrationPanel = ({ id, comparisonId, migration, copied, label, onCopy }: MigrationPanelProps) => (
  <section className="migration" aria-labelledby={`${id} ${comparisonId}`}>
    <h4 id={id}>{label('ui.changes.migration.title')}</h4>
    {migration.command === null ? <p>{migration.waiting}</p> : (
      <>
        <CommandToCopy command={migration.command} copy={label('ui.changes.migration.copy')}
          copied={copied === 'list' ? label('ui.changes.migration.copied') : ''} onCopy={() => onCopy('list')} />
        <p>{migration.does}</p>
        <figure aria-labelledby={`${id}-result`}>
          <figcaption id={`${id}-result`}>{label('ui.changes.migration.result')}</figcaption>
          <pre><code>{migration.result}</code></pre>
        </figure>
        <p>{migration.apply.does}</p>
        <CommandToCopy command={migration.apply.command} copy={label('ui.changes.migration.apply.copy')}
          copied={copied === 'apply' ? label('ui.changes.migration.apply.copied') : ''} onCopy={() => onCopy('apply')} />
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
