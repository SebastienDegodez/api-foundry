// The recette address of an API, a card beside its operations (FR-502): the address its owner team declared, the command that
// calls it and the variable of the secret, or why there is none; for the owner team only, the field that declares or changes
// it and « Retirer l'adresse », disabled and described by the right missing for a member who does not manage its APIs; the journal of the decisions. Every expression is a field of the ViewModel.
import { useRef } from 'react';
import type { SentencePart } from '../../application/recette';
import type { ApiRecetteViewModel } from '../useApiRecetteViewModel/useApiRecetteViewModel';

export type ApiRecetteViewProps = { viewModel: ApiRecetteViewModel };

// A sentence whose option and variable are code; the command is code already, its option is only kept whole.
const Sentence = ({ parts, as: Tag = 'code' }: { parts: SentencePart[]; as?: 'code' | 'span' }) =>
  parts.map(({ text, kind }) => (kind ? <Tag key={kind} className={kind}>{text}</Tag> : text));

export const ApiRecetteView = ({ viewModel: vm }: ApiRecetteViewProps) => {
  const { label, form } = vm;
  const field = useRef<HTMLInputElement>(null);
  if (!vm.shown) {
    return null;
  }
  // Once pressed, « Enregistrer » is disabled and « Retirer » leaves the page: the focus goes to the field, not nowhere.
  const decide = (action: () => void) => {
    field.current?.focus();
    action();
  };
  return (
    <section id="api-recette" className="card recette" aria-labelledby="api-recette-title">
      <h4 id="api-recette-title">{label('ui.recette.title')}</h4>
      {vm.address ? (
        <>
          <p className="address"><code>{vm.address}</code></p>
          <p className="command"><code><Sentence parts={vm.command} as="span" /></code></p>
          <p className="note"><Sentence parts={vm.secret} /></p>
        </>
      ) : <p className="none">{vm.none}</p>}
      <p className="note"><Sentence parts={vm.lead} /></p>
      {form ? (
        <form onSubmit={event => { event.preventDefault(); decide(vm.save); }}>
          <label htmlFor="api-recette-address">{label('ui.recette.address')}</label>
          <input ref={field} id="api-recette-address" type="text" inputMode="url" autoComplete="off" autoCapitalize="none" spellCheck={false}
            aria-describedby={form.missingRight ? 'api-recette-hint api-recette-missing-right' : 'api-recette-hint'} disabled={form.missingRight !== null} readOnly={form.busy} value={form.typed} onChange={event => vm.type(event.target.value)} />
          <p id="api-recette-hint" className="note">{label('ui.recette.address.hint')}</p>
          <div className="actions">
            <button type="submit" className="primary small" disabled={!form.canSave}
              aria-describedby={form.missingRight ? 'api-recette-missing-right' : undefined}>{label('ui.recette.save')}</button>
            {vm.address ? (
              <button type="button" className="secondary small" disabled={!form.canWithdraw}
                aria-describedby={form.missingRight ? 'api-recette-missing-right' : undefined} onClick={() => decide(vm.withdraw)}>{label('ui.recette.withdraw')}</button>
            ) : null}
          </div>
          {form.missingRight ? <p id="api-recette-missing-right" className="missing-right">{form.missingRight}</p> : null}
          <p className="done" role="status">{vm.done}</p>
        </form>
      ) : null}
      {vm.journal.length > 0 ? (
        <>
          <h5 id="api-recette-journal">{label('ui.recette.journal')}</h5>
          <ul className="journal" aria-labelledby="api-recette-journal">
            {vm.journal.map(decision => <li key={decision.at}>{decision.line}</li>)}
          </ul>
        </>
      ) : null}
    </section>
  );
};
