<script>
  // The field-level differences of a fixed contract (PRD §19, Détail d'un
  // écart, zones 1 and 2; E1.14): for each operation, its title with the chip
  // of its worst verdict (« POST /orders ✕ Breaking »), what it was read from
  // and how it was compared, then each classified change as a row: the field,
  // what the current contract says of it, what the fixed contract says, and the
  // impact for its consumers. Every figure comes from diff.classifier v1,
  // through the preview the HTTP resources return.
  import { fieldDifferences, suggestedVersion, verdictMark } from '../lib/correction.js';

  let { label, preview, onBack, onAudit } = $props();

  let compatibility = $derived(preview.compatibility);
  let blocks = $derived(fieldDifferences(label, compatibility));
  let version = $derived(suggestedVersion(label, compatibility));
  let source = $derived(label(`ui.audit.source.kind.${preview.source}`));
</script>

<section id="differences" class="differences" aria-labelledby="differences-heading">
  <nav class="crumbs" aria-label={label('ui.preview.crumbs')}>
    <button type="button" class="link" onclick={onAudit}>{label('ui.tab.audit')}</button> /
    <button type="button" class="link" onclick={onBack}>{label('ui.preview.proposed')}</button> /
    {preview.apiName} {preview.apiVersion}
  </nav>
  <div class="zone-header">
    <div>
      <h2 id="differences-heading">{label('ui.differences.heading')}</h2>
      <p>{label('ui.differences.intro')}</p>
    </div>
    <div class="actions">
      <button type="button" onclick={onBack}>{label('ui.differences.back')}</button>
    </div>
  </div>

  {#each blocks as block (block.operation)}
    <article class="operation" aria-label={block.operation}>
      <h3 class="title">
        <span class="api-chip"><span class="protocol">REST</span><span class="api">{preview.apiName}
          {preview.apiVersion}</span></span>
        <code class="operation-name">{block.operation}</code>
        <span class="verdict-chip {block.verdict}">{verdictMark(block.verdict)} {block.label}</span>
      </h3>
      <div class="chips">
        <span class="chip">{label('ui.differences.source', source)} · <code>{preview.path}</code></span>
        <span class="chip">{label('ui.differences.compared', compatibility.algorithm)}</span>
        <span class="chip">{version}</span>
      </div>
      <section class="card">
        <h4>{label('ui.differences.heading')}</h4>
        <table class="fields">
          <thead>
            <tr>
              <th scope="col">{label('ui.differences.column.field')}</th>
              <th scope="col">{label('ui.differences.column.contract')}</th>
              <th scope="col">{label('ui.differences.column.proposed')}</th>
              <th scope="col">{label('ui.differences.column.impact')}</th>
            </tr>
          </thead>
          <tbody>
            {#each block.rows as row, index (index)}
              <tr>
                <td class="field"><code>{row.field}</code></td>
                <td class="contract">{row.contract}</td>
                <td class="proposed">{row.proposed}</td>
                <td class="impact {row.verdict}">{verdictMark(row.verdict)} {row.label}</td>
              </tr>
            {/each}
          </tbody>
        </table>
      </section>
    </article>
  {:else}
    <p id="differences-none" class="none">{compatibility.compatibility === 'unavailable'
      ? label('ui.compatibility.unavailable') : label('ui.compatibility.none')}</p>
  {/each}
</section>

<style>
  h2, h3, h4 {
    margin: 0;
  }
  code {
    font-family: var(--mono);
    font-size: 0.85em;
  }
  .crumbs {
    font-size: 0.85em;
    color: var(--muted);
    margin-bottom: 0.75em;
  }
  .link {
    font: inherit;
    background: none;
    border: none;
    padding: 0;
    color: var(--primary);
    text-decoration: underline;
    cursor: pointer;
  }
  .zone-header {
    display: grid;
    grid-template-columns: minmax(0, 1fr) auto;
    gap: 1em;
    align-items: start;
    margin-bottom: 1.25em;
  }
  .zone-header h2 {
    font-size: 1.3em;
  }
  .zone-header p {
    margin: 0.2em 0 0;
  }
  button {
    font: inherit;
    font-weight: 600;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 4px;
    padding: 0.5em 1em;
    cursor: pointer;
  }
  .operation {
    margin-bottom: 1.5em;
  }
  .title {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.6em;
    font-weight: 400;
  }
  .api-chip {
    display: inline-flex;
    font-family: var(--mono);
    font-size: 0.8em;
  }
  .protocol {
    background: var(--rest);
    color: var(--on-chip);
    font-weight: 600;
    padding: 0.3em 0.45em;
    border-radius: 3px 0 0 3px;
  }
  .api {
    background: var(--soft);
    padding: 0.3em 0.45em;
    border-radius: 0 3px 3px 0;
  }
  .operation-name {
    font-size: 1.35em;
    font-weight: 500;
  }
  .verdict-chip {
    font-size: 0.95em;
    font-weight: 600;
    color: var(--accepted);
  }
  .verdict-chip.breaking, .impact.breaking {
    color: var(--rejected);
  }
  .verdict-chip.risky, .impact.risky {
    color: var(--ai);
  }
  .chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
    margin: 0.6em 0 0.9em;
  }
  .chip {
    font-size: 0.8em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0.15em 0.7em;
    background: var(--surface);
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1em 1.25em;
    overflow-x: auto;
  }
  .card h4 {
    font-size: 1.15em;
    margin-bottom: 0.75em;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    font-size: 0.95em;
  }
  th {
    text-align: left;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.5em 0.75em 0.75em 0;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.8em 0.75em 0.8em 0;
    border-bottom: 1px solid var(--line);
    vertical-align: top;
  }
  tbody tr:last-child td {
    border-bottom: none;
  }
  .impact {
    font-weight: 600;
    white-space: nowrap;
    color: var(--accepted);
  }
  .none {
    color: var(--muted);
  }
  @media (max-width: 640px) {
    .zone-header {
      grid-template-columns: minmax(0, 1fr);
    }
  }
</style>
