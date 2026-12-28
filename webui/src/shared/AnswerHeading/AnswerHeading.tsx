import type { AnswerLine } from '../kernel/answers';

// What tells a response from the others before it is opened: its status, what the contract says of it and what it carries.
export const AnswerHeading = ({ line }: { line: AnswerLine }) => (
  <>
    <code className="status">{line.status}</code>
    {' '}
    <span className="about">
      {line.description ? <span className="said">{line.description}</span> : null}
      {line.description ? ' ' : null}
      <span className="content">{line.content}</span>
    </span>
  </>
);
