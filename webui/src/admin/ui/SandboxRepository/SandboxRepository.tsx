import type { SandboxRepositoryViewModel } from '../useSandboxRepositoryViewModel/useSandboxRepositoryViewModel';
import './SandboxRepository.css';

export type SandboxRepositoryProps = { sandbox: SandboxRepositoryViewModel };

// The sandbox repository (FR-604): the one in force with how its workflow stands and the pull requests open there, and the
// field that declares one. Foundry never creates a repository, nor merges its workflow. Every expression is a field of the ViewModel.
export const SandboxRepository = ({ sandbox: { label, declared, ...vm } }: SandboxRepositoryProps) => (
  <section className="card sandbox-repository" aria-labelledby="sandbox-repository-title">
    <h3 id="sandbox-repository-title">{label('ui.admin.sandbox.title')}</h3>
    <p className="hint">{label('ui.admin.sandbox.intro')}</p>
    {declared ? (
      <>
        <p>{declared.text}</p>
        <p className={declared.inPlace ? 'workflow in-place' : 'workflow'}>{declared.workflow}</p>
        {declared.links.length > 0 ? (
          <ul>
            {declared.links.map(link => <li key={link.href}><a href={link.href} target="_blank" rel="noreferrer">{link.text}</a></li>)}
          </ul>
        ) : null}
      </>
    ) : <p className="empty">{label('ui.admin.sandbox.none')}</p>}
    <form onSubmit={vm.declare}>
      <label>
        {label('ui.admin.sandbox.field.repository')}
        <input type="text" value={vm.repository} onChange={event => vm.typeRepository(event.target.value)} placeholder="acme-org/sandbox" spellCheck={false} autoComplete="off" />
      </label>
      <button type="submit" className={declared ? 'secondary small' : 'primary small'} disabled={!vm.declarable}>{vm.action}</button>
    </form>
    {declared ? <p className="hint">{label('ui.admin.sandbox.replace.hint')}</p> : null}
    <output>{vm.done}</output>
    {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
  </section>
);
