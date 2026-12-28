import { Fragment } from 'react';
import type { AnswersView } from '../kernel/answers';
import type { Label } from '../kernel/labels';
import { AnswerHeading } from '../AnswerHeading/AnswerHeading';
import { FieldMeaning } from '../FieldMeaning/FieldMeaning';
import { FieldName } from '../FieldName/FieldName';
import './AnswerList.css';

export type AnswerListProps = {
  label: Label;
  // The title that names the list.
  labelledBy: string;
  // The operation they answer: another one opens its own first response.
  operation: string;
  answers: AnswersView;
};

// The responses of an operation, each by its status, what the contract says of it and what it carries; opened, its fields with
// their type and rules, in place of those of the one opened before. A response without field has nothing to open.
export const AnswerList = ({ label, labelledBy, operation, answers }: AnswerListProps) => answers.note ? <p className="empty">{answers.note}</p> : (
  <ul className="answer-list" aria-labelledby={labelledBy}>
    {answers.lines.map(line => (
      <li key={`${operation} ${line.status}`}>
        {line.rows.length === 0 ? <p className="heading"><AnswerHeading line={line} /></p> : (
          <details name={`answers of ${operation}`} open={line.opened}>
            <summary className="heading"><AnswerHeading line={line} /></summary>
            <table aria-label={label('ui.operations.answers.of', line.status)}>
              <thead>
                <tr>
                  <th scope="col">{label('ui.operations.field')}</th>
                  <th scope="col">{label('ui.operations.type')}</th>
                  <th scope="col">{label('ui.operations.rule')}</th>
                </tr>
              </thead>
              <tbody>
                {line.rows.map(row => (
                  <Fragment key={row.name}>
                    <tr>
                      <th scope="row"><FieldName name={row.name} deprecated={row.meaning.deprecated} /></th>
                      <td className="type">{row.type}</td>
                      <td className="rule">{row.rule}</td>
                    </tr>
                    <FieldMeaning label={label} meaning={row.meaning} columns={3} />
                  </Fragment>
                ))}
              </tbody>
            </table>
          </details>
        )}
      </li>
    ))}
  </ul>
);
