// The page of an operation at the « Portail partenaires » (FR-607, FR-104): « Retour à acme-payments », the operation, its
// API with « version 2.3.0 » and « vérifiée le 2026-12-10 », its key, its group and what the contract says of it; the
// fields of its request (« Champ », « Type », « Règle »), then of each of its responses; its verified examples, each « relu par l'équipe propriétaire le
// 2027-01-05 »; « Markdown pour un agent », the same page in Markdown, shown once asked with the link to download it.
// « Page introuvable » for an operation unknown or of an API not open, without its name. Every expression is a field of
// the ViewModel.
import { Fragment } from 'react';
import { AccessLine } from '../../../shared/AccessLine/AccessLine';
import { AnswerList } from '../../../shared/AnswerList/AnswerList';
import { FieldMeaning } from '../../../shared/FieldMeaning/FieldMeaning';
import { FieldName } from '../../../shared/FieldName/FieldName';
import type { PartnerOperationViewModel } from '../usePartnerOperationViewModel/usePartnerOperationViewModel';
import '../PartnerPortalView/PartnerPortalView.css';

export type PartnerOperationViewProps = { viewModel: PartnerOperationViewModel };

export const PartnerOperationView = ({ viewModel: vm }: PartnerOperationViewProps) => {
  if (!vm.page && !vm.notFound) {
    return null;
  }
  return (
    <section id="partner-portal" aria-labelledby="partner-operation-title">
      <a className="back" href={vm.back.href}>{vm.back.text}</a>
      {vm.page ? (
        <>
          <h2 id="partner-operation-title">{vm.page.name}</h2>
          <p className="facts">
            <span>{vm.page.api.name}</span>
            <span className="version">{vm.page.api.version}</span>
            <span className="verified">{vm.page.api.verified}</span>
          </p>
          <p className="facts">
            <code className="key">{vm.page.key}</code>
            {vm.page.group ? <span className="group">{vm.page.group}</span> : null}
          </p>
          {vm.page.description ? <p className="description">{vm.page.description}</p> : null}
          {vm.page.access ? <AccessLine label={vm.label} access={vm.page.access} /> : null}
          <p><a href={vm.tools}>{vm.label('ui.partnerPortal.tools')}</a></p>
          <h3 id="partner-fields-title">{vm.label('ui.partnerPortal.fields')}</h3>
          {vm.page.fields.length === 0 ? <p className="empty">{vm.label('ui.operations.noField')}</p> : (
            <table aria-labelledby="partner-fields-title">
              <thead>
                <tr>
                  <th scope="col">{vm.label('ui.operations.field')}</th>
                  <th scope="col">{vm.label('ui.operations.type')}</th>
                  <th scope="col">{vm.label('ui.operations.rule')}</th>
                </tr>
              </thead>
              <tbody>
                {vm.page.fields.map(row => (
                  <Fragment key={row.key}>
                    <tr>
                      <th scope="row">
                        <FieldName name={row.name} deprecated={row.meaning.deprecated} />
                        {row.place ? <span className="place">{row.place}</span> : null}
                      </th>
                      <td>{row.type}</td>
                      <td>{row.rule}</td>
                    </tr>
                    <FieldMeaning label={vm.label} meaning={row.meaning} columns={3} />
                  </Fragment>
                ))}
              </tbody>
            </table>
          )}
          {vm.page.answers ? (
            <>
              <h3 id="partner-answers-title">{vm.label('ui.operations.answers')}</h3>
              <AnswerList label={vm.label} labelledBy="partner-answers-title" operation={vm.page.key} answers={vm.page.answers} />
            </>
          ) : null}
          <h3 id="partner-examples-title">{vm.label('ui.partnerPortal.examples')}</h3>
          {vm.page.examples.length === 0 ? <p className="empty">{vm.label('ui.partnerPortal.examples.none')}</p> : (
            <ul className="examples" aria-labelledby="partner-examples-title">
              {vm.page.examples.map(example => (
                <li key={example.name}>
                  <span className="name">{example.name}</span>
                  <span className="trace">{example.trace}</span>
                </li>
              ))}
            </ul>
          )}
          <button type="button" className="markdown" onClick={vm.readContext}>{vm.label('ui.partnerPortal.markdown')}</button>
          {vm.context ? (
            <section className="context" aria-label={vm.context.title}>
              <pre>{vm.context.text}</pre>
              <a href={vm.context.file.href} download={vm.context.file.name}>{vm.context.file.text}</a>
            </section>
          ) : null}
        </>
      ) : <h2 id="partner-operation-title">{vm.label('ui.partnerPortal.notFound')}</h2>}
    </section>
  );
};
