import { Fragment } from 'react';
import type { LinksSection, WorkflowsViewModel } from '../useWorkflowsViewModel';

export type ContractLinksProps = Pick<WorkflowsViewModel, 'label'> & { links: LinksSection };

// The links deduced from traffic that the workflows chain, proposed to the contract with their diff (E3.7).
export const ContractLinks = ({ links, label }: ContractLinksProps) => (
  <section id="contract-links" aria-labelledby="contract-links-title">
    <h4 id="contract-links-title">{links.title}
      <span className="lines"><span className="added-count">+{links.added}</span> <span className="removed-count">−{links.removed}</span></span></h4>
    <p className="intro">{label('ui.workflows.links.intro')}</p>
    <ul id="contract-links-added">{links.links.map((link, index) => <li key={index}>{link}</li>)}</ul>
    {links.refused.length ? (
      <>
        <p className="unread">{label('ui.workflows.links.refused')}</p>
        <ul id="contract-links-refused">{links.refused.map((link, index) => <li key={index}>{link}</li>)}</ul>
      </>
    ) : null}
    {links.hunks.length ? (
      <>
        <pre id="contract-links-diff">
          {links.hunks.map((hunk, at) => (
            <Fragment key={at}>
              <div className="hunk">{hunk.header}</div>
              {hunk.lines.map((line, index) => <div key={index} className={line.kind}>{line.text}</div>)}
            </Fragment>
          ))}
        </pre>
        <p className="actions">
          <button type="button" id="download-contract-links" className="secondary" disabled={links.download.disabled}
            onClick={links.download.run}>{label('ui.workflows.links.download')}</button>
        </p>
      </>
    ) : null}
  </section>
);
