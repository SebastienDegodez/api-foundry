import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { resolve } from 'node:path';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { labelOf } from '../../../shared/kernel/labels';
import { aVersionComparison } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { migrationBlock, type MigrationCopy } from '../../application/changes';
import { MigrationPanel } from './MigrationPanel';

// The words of Foundry's own message files, in both languages.
const labelsOf = (file: string) => messageFile(resolve(process.cwd(), '..', `src/Foundry.Infrastructure/Resources/i18n/${file}.properties`));
const LANGUAGES = [
  { language: 'French', file: 'messages_fr', title: 'Migrer depuis votre poste', copy: 'Copier la commande', copied: 'Commande copiée',
    does: 'Cette commande liste les appels de votre code .NET touchés par les changements cassants, avec un correctif quand un guide de migration publié le donne, sans rien modifier dans votre dépôt.',
    copyApply: 'Copier la commande avec --apply', copiedApply: 'Commande avec --apply copiée',
    applies: 'Avec --apply, elle écrit dans votre dépôt les correctifs qu\'elle montre, et rien d\'autre :',
    result: 'La forme du résultat, sur un dépôt d\'exemple', fix: 'src/Api.cs:118 customerId requis · orders.create, requête',
    without: '  sans correctif : aucun guide de migration publié', count: '1 correctif proposé, rien n\'est appliqué sans --apply',
    needs: 'Elle demande :', client: 'à la racine de votre dépôt, le code déjà généré à la v2.4.1 par foundry client generate acme-orders --lang csharp',
    lock: 'Sans verrou (kiota-lock.json), foundry client generate part de la version en vigueur : du code généré maintenant n\'a rien à migrer vers elle.',
    tools: 'le SDK .NET, et Kiota dans la version que donne l\'onglet SDK',
    waiting: 'La commande sera ici une fois la v3.0.0 fusionnée : foundry migrate refuse une version seulement proposée, qui peut encore changer.' },
  { language: 'English', file: 'messages', title: 'Migrate from your machine', copy: 'Copy the command', copied: 'Command copied',
    does: 'This command lists the calls of your .NET code that the breaking changes touch, with a fix when a published migration guide gives one, and changes nothing in your repository.',
    copyApply: 'Copy the command with --apply', copiedApply: 'Command with --apply copied',
    applies: 'With --apply, it writes in your repository the fixes it shows, and nothing else:',
    result: 'What the result looks like, on an example repository', fix: 'src/Api.cs:118 customerId required · orders.create, request',
    without: '  no fix: no migration guide published', count: '1 fix proposed, nothing is applied without --apply',
    needs: 'It needs:', client: 'at the root of your repository, the code already generated at v2.4.1 by foundry client generate acme-orders --lang csharp',
    lock: 'Without a lock (kiota-lock.json), foundry client generate starts from the version in force: code generated now has nothing to migrate to it.',
    tools: 'the .NET SDK, and Kiota in the version the SDK tab gives',
    waiting: 'The command will be here once v3.0.0 is merged: foundry migrate refuses a version that is only proposed, as it may still change.' }
];

const shown = (file: string, state: 'merged' | 'proposed', copied: MigrationCopy | null = null) => {
  const labels = labelsOf(file);
  const onCopy = vi.fn();
  render(
    <>
      <h3 id="versions">v2.4.1 → v3.0.0</h3>
      <MigrationPanel id="migration" comparisonId="versions" migration={migrationBlock(labels, 'acme-orders', aVersionComparison({ state }))!}
        copied={copied} label={key => labelOf(labels, key)} onCopy={onCopy} />
    </>
  );
  return { onCopy };
};

describe.each(LANGUAGES)('the panel « Migrer depuis votre poste » in $language', words => {
  afterEach(cleanup);

  it('gives the command to copy, what it does and what it needs', () => {
    const { onCopy } = shown(words.file, 'merged');
    const panel = within(screen.getByRole('region', { name: `${words.title} v2.4.1 → v3.0.0` }));

    expect(panel.getByRole('heading', { name: words.title })).toBeTruthy();
    expect(panel.getByText('foundry migrate acme-orders --to 3.0.0')).toBeTruthy();
    expect(panel.getByText(words.does)).toBeTruthy();
    expect(within(panel.getByRole('list', { name: words.needs })).getAllByRole('listitem').map(item => item.textContent)).toEqual([`${words.client}${words.lock}`, words.tools]);
    expect(panel.getAllByRole('status').map(status => status.textContent)).toEqual(['', '']);

    fireEvent.click(panel.getByRole('button', { name: words.copy }));
    expect(onCopy).toHaveBeenCalledExactlyOnceWith('list');
  });

  it('gives the variant that writes the fixes, and the shape of the result', () => {
    const { onCopy } = shown(words.file, 'merged');
    const panel = within(screen.getByRole('region', { name: `${words.title} v2.4.1 → v3.0.0` }));

    expect(panel.getByText(words.applies)).toBeTruthy();
    expect(panel.getByText('foundry migrate acme-orders --to 3.0.0 --apply')).toBeTruthy();
    const result = within(panel.getByRole('figure', { name: words.result }));
    expect(result.getByRole('code').textContent!.split('\n')).toEqual([
      words.fix, '  - new OrderRequest { Amount = amount }', '  + new OrderRequest { Amount = amount, CustomerId = customerId }',
      expect.stringContaining('src/Api.cs:205'), words.without, words.count
    ]);

    fireEvent.click(panel.getByRole('button', { name: words.copyApply }));
    expect(onCopy).toHaveBeenCalledExactlyOnceWith('apply');
  });

  it('announces the command copied beside its own button', () => {
    shown(words.file, 'merged', 'list');
    expect(screen.getAllByRole('status').map(status => status.textContent)).toEqual([words.copied, '']);
    cleanup();
    shown(words.file, 'merged', 'apply');
    expect(screen.getAllByRole('status').map(status => status.textContent)).toEqual(['', words.copiedApply]);
  });

  it('gives no command for a version only proposed, and says why', () => {
    shown(words.file, 'proposed');
    expect(screen.getByText(words.waiting)).toBeTruthy();
    expect(screen.queryByRole('button')).toBeNull();
    expect(screen.queryByText(/--to/)).toBeNull();
  });
});
