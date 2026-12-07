import type { ReviewViewModel } from '../useReviewViewModel';

export type ExamplePreviewProps = { preview: ReviewViewModel['preview']; label: ReviewViewModel['label'] };

// Zone 4: the call and the answer of the example selected, then the whole example.
export const ExamplePreview = ({ preview, label }: ExamplePreviewProps) => (
  <section className="card" aria-labelledby="example-preview-heading">
    <h3 id="example-preview-heading">{preview.heading}</h3>
    {preview.example ? (
      <>
        <pre className="example-summary">
          <span className="call">{preview.example.call}</span>
          {preview.example.requestBody ? <>{'\n'}{preview.example.requestBody}</> : null}
          {preview.example.answer ? <>{'\n'}<span className="answer">{preview.example.answer}</span></> : null}
          {preview.example.responseBody ? <>{'\n'}{preview.example.responseBody}</> : null}
        </pre>
        <details className="full">
          <summary>{label('ui.review.preview.full')}</summary>
          <pre className="example-full">{preview.example.full}</pre>
        </details>
      </>
    ) : <p className="hint">{label('ui.review.preview.none')}</p>}
  </section>
);
