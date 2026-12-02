<script>
  // The Review screen (PRD §19, Revue des exemples; E5.1): the header of the
  // proposal (zone 1), the filters by technique (zone 2), the examples with
  // their technique, value origins, trace and decision (zone 3), the preview of
  // the selected example (zone 4), why it is there (zone 5) and the delivery
  // bar (zone 6). Accept, Correct and Reject each run one use case, the same
  // one as « foundry review accept | correct | reject » (E5.4). The editor of an
  // example asks Foundry at each keystroke what the contract says of the value
  // typed, shows the refusal under its field and blocks Accept while a value is
  // refused; zone 4 follows the values typed (E5.5).
  import { citation, techniqueLabel } from '../lib/labels.js';
  import { clockTime, corrected, fieldOf, itemKey, latestDecisions, numbered, originKinds, shown, tally,
    techniqueFilters, techniqueSubtitle, valuesByOrigin } from '../lib/review.js';
  import { editedSummary, exampleSummaries } from '../lib/examples.js';
  import { asEdited, blocked, changes, CHECKING, latestOnly, verdictOf } from '../lib/editor.js';

  let { proposal, decisions, label, labels, settings, language, focusItem, download, onDecide, onValidate,
    onApprove, onPreview } = $props();

  let technique = $state(null);
  let selectedKey = $state(null);
  let editing = $state(null);
  let corrections = $state({});
  let verdicts = $state({});
  const turns = latestOnly();
  const WAIT = 200;
  let timers = {};
  let rejecting = $state(null);
  let reason = $state('');

  let items = $derived(numbered(proposal.items));
  let filters = $derived(techniqueFilters(items));
  let visible = $derived(shown(items, technique));
  let latest = $derived(latestDecisions(decisions));
  let counts = $derived(tally(items));
  let selected = $derived(items.find(item => itemKey(item) === selectedKey) ?? items[0]);
  let summaries = $derived(exampleSummaries(proposal.files, items));
  let example = $derived(selected
    ? (editing === itemKey(selected)
      ? editedSummary(proposal.files, selected, changes(selected, corrections))
      : summaries.get(itemKey(selected)))
    : null);
  let editorBlocked = $derived(blocked(verdicts));

  $effect(() => {
    if (focusItem && items.some(item => itemKey(item) === focusItem)) {
      selectedKey = focusItem;
    }
  });

  function decisionText(item) {
    const entry = latest.get(itemKey(item));
    const by = entry ? [entry.reviewer, clockTime(entry.decidedAt, language)] : ['—', '—'];
    return label(`ui.decision.${item.decision}.by`, ...by);
  }

  function rejectionReason(item) {
    return latest.get(itemKey(item))?.reason ?? '';
  }

  function startEditing(item) {
    rejecting = null;
    editing = itemKey(item);
    selectedKey = itemKey(item);
    corrections = Object.fromEntries(item.values.map(value => [value.path, value.value]));
    Object.values(timers).forEach(clearTimeout);
    timers = {};
    verdicts = {};
  }

  // Each keystroke asks Foundry what the contract says of the value typed,
  // once typing pauses; only the answer to the latest keystroke of this field
  // of this example counts. Accept waits for it.
  function check(item, path) {
    verdicts[path] = CHECKING;
    clearTimeout(timers[path]);
    timers[path] = setTimeout(() => ask(item, path), WAIT);
  }

  async function ask(item, path) {
    const latest = turns.ask(`${itemKey(item)} ${path}`);
    try {
      const answer = await onValidate(item, path, corrections[path]);
      if (latest() && editing === itemKey(item)) {
        verdicts[path] = verdictOf(answer);
      }
    } catch (error) {
      if (latest() && editing === itemKey(item)) {
        verdicts[path] = { state: 'refused', messages: [error.message] };
      }
    }
  }

  // The class of zone 3, following the editor while the item is edited.
  function subtitleOf(item) {
    return techniqueSubtitle(editing === itemKey(item) ? asEdited(item, corrections) : item,
      summaries.get(itemKey(item))?.status);
  }

  function verdictText(verdict) {
    if (verdict.state === 'conforms') {
      return `✓ ${label('ui.correct.conforms')}`;
    }
    return verdict.state === 'checking' ? label('ui.correct.checking') : verdict.messages.join('; ');
  }

  function startRejecting(item) {
    editing = null;
    rejecting = itemKey(item);
    reason = '';
  }

  // Every changed value is corrected, one after the other; a refused one stops
  // the editor where it is, with Foundry's reason.
  async function saveCorrections(item) {
    for (const [path, value] of Object.entries(changes(item, corrections))) {
      if (!(await onDecide('correct', item, { path, value }))) {
        return false;
      }
    }
    editing = null;
    return true;
  }

  // Accept the example as corrected (E5.5): its corrections first, then the
  // acceptance.
  async function acceptCorrected(item) {
    if (await saveCorrections(item)) {
      await onDecide('accept', item);
    }
  }

  async function reject(item) {
    await onDecide('reject', item, { reason });
    rejecting = null;
  }
</script>

<section class="review" aria-labelledby="review-heading">
  <header class="zone-header">
    <span class="protocol">REST</span>
    <span class="api">{proposal.apiName} {proposal.apiVersion}</span>
    <h2 id="review-heading">{label('ui.review.heading')}</h2>
    <span class="proposal-id">{label('ui.review.proposal')} <code>{proposal.proposalId}</code></span>
    <span class="seed">{label('ui.review.seed')} <code>foundry.seed = {settings?.seed ?? '—'}</code>
      · {label('ui.review.autoAcceptOff')}</span>
  </header>

  <div class="filters" role="group" aria-label={label('ui.review.filters')}>
    {#each filters as filter (filter.technique ?? 'all')}
      <button type="button" class="filter" aria-pressed={technique === filter.technique}
        onclick={() => (technique = filter.technique)}>
        {filter.technique ? techniqueLabel(labels, filter.technique) : label('ui.review.all')}
        <span class="filter-count">{filter.count}</span>
      </button>
    {/each}
  </div>

  <div class="columns">
    <div class="main">
      <section class="card examples" aria-labelledby="examples-heading">
        <h3 id="examples-heading" class="visually-hidden">{label('ui.examples')}</h3>
        <div class="row heading" aria-hidden="true">
          <span>{label('ui.review.column.example')}</span>
          <span>{label('ui.review.column.technique')}</span>
          <span>{label('ui.review.column.origins')}</span>
          <span>{label('ui.review.column.trace')}</span>
          <span>{label('ui.review.column.score')}</span>
          <span>{label('ui.review.column.decision')}</span>
        </div>
        <ul id="items" aria-labelledby="examples-heading">
          {#each visible as item (itemKey(item))}
            <li id={itemKey(item)} class="row item {item.decision}" class:selected={itemKey(item) === itemKey(selected)}>
              <div class="example">
                <span class="number">#{item.number}</span>
                <code class="operation">{item.operation}</code>
                <button type="button" class="item-name" aria-pressed={itemKey(item) === itemKey(selected)}
                  onclick={() => (selectedKey = itemKey(item))}>{item.itemName}</button>
              </div>
              <div class="technique-cell">
                <span class="technique">{techniqueLabel(labels, item.technique)}</span>
                {#if subtitleOf(item)}
                  <span class="class-subtitle">{subtitleOf(item)}</span>
                {/if}
                {#if item.algorithm}<code class="algorithm">{item.algorithm}</code>{/if}
              </div>
              <div class="origins">
                {#each originKinds(item) as kind (kind)}
                  <span class="origin origin-{kind}">{label(`ui.origin.kind.${kind}`)}</span>
                {/each}
              </div>
              <div class="trace">
                {#if item.scenario}<code>{item.scenario.reference}</code>{:else}<span aria-hidden="true">—</span>{/if}
              </div>
              <div class="score"><span aria-hidden="true">—</span></div>
              <div class="decision">
                {#if corrected(item)}<span class="corrected">{label('ui.decision.corrected')}</span>{/if}
                {#if item.decision === 'pending' && editing !== itemKey(item)}
                  <div class="actions">
                    <button type="button" class="primary" onclick={() => onDecide('accept', item)}>
                      {label('ui.accept')}</button>
                    <button type="button" onclick={() => startEditing(item)}>{label('ui.edit')}</button>
                    <button type="button" onclick={() => startRejecting(item)}>{label('ui.reject')}</button>
                  </div>
                {:else if item.decision !== 'pending'}
                  <p class="verdict {item.decision}">{decisionText(item)}</p>
                  {#if item.decision === 'rejected' && rejectionReason(item)}
                    <p class="reason">{label('ui.decision.reason', rejectionReason(item))}</p>
                  {/if}
                {/if}
              </div>
              {#if editing === itemKey(item)}
                <form class="panel" aria-label={label('ui.correct.heading', item.itemName)}
                  onsubmit={event => { event.preventDefault(); saveCorrections(item); }}>
                  {#each item.values as value, index (value.path)}
                    {@const verdict = verdicts[value.path]}
                    <div class="field" class:refused={verdict?.state === 'refused'}>
                      <label for="edit-{item.number}-{index}"><code>{value.path}</code></label>
                      <input id="edit-{item.number}-{index}" type="text" bind:value={corrections[value.path]}
                        aria-invalid={verdict?.state === 'refused' ? 'true' : 'false'}
                        aria-describedby={verdict ? `verdict-${item.number}-${index}` : undefined}
                        oninput={() => check(item, value.path)}>
                      {#if verdict}
                        <p id="verdict-{item.number}-{index}" class="conformance {verdict.state}" role="status">
                          {verdictText(verdict)}</p>
                      {/if}
                    </div>
                  {/each}
                  {#if item.values.length === 0}<p class="hint">{label('ui.correct.nothing')}</p>{/if}
                  <div class="actions">
                    <button type="button" class="primary" disabled={editorBlocked}
                      onclick={() => acceptCorrected(item)}>{label('ui.accept')}</button>
                    <button type="submit" disabled={editorBlocked}>{label('ui.correct.save')}</button>
                    <button type="button" onclick={() => (editing = null)}>{label('ui.cancel')}</button>
                  </div>
                </form>
              {/if}
              {#if rejecting === itemKey(item)}
                <form class="panel" aria-label={label('ui.reject.heading', item.itemName)}
                  onsubmit={event => { event.preventDefault(); reject(item); }}>
                  <label class="field">
                    <span>{label('ui.reject.reason')}</span>
                    <input type="text" bind:value={reason}>
                  </label>
                  <div class="actions">
                    <button type="submit" class="danger" disabled={reason.trim() === ''}>
                      {label('ui.reject.confirm')}</button>
                    <button type="button" onclick={() => (rejecting = null)}>{label('ui.cancel')}</button>
                  </div>
                </form>
              {/if}
            </li>
          {/each}
        </ul>
      </section>

      {#if proposal.notes.length > 0}
        <ul id="proposal-notes" class="card notes">
          {#each proposal.notes as note, index (index)}
            <li class="note">{label(`ui.proposalNote.${note.reason}`, ...note.parameters)}</li>
          {/each}
        </ul>
      {/if}
      {#if proposal.notices.length > 0}
        <section class="card">
          <h3 id="notices-heading">{label('ui.notices')}</h3>
          <ul id="notices" aria-labelledby="notices-heading">
            {#each proposal.notices as notice, index (index)}
              <li>{label('ui.notice', notice.operation, notice.message)}</li>
            {/each}
          </ul>
        </section>
      {/if}
      <section class="card">
        <details class="uncovered">
          <summary><h3 id="uncovered-heading">{label('ui.uncovered.count', proposal.uncovered.length)}</h3></summary>
          <ul id="uncovered" aria-labelledby="uncovered-heading">
            {#each proposal.uncovered as gap, index (index)}
              <li>{label('ui.gap', gap.operation, gap.field || label('ui.gap.operation'), citation(labels, gap), gap.message)}</li>
            {/each}
          </ul>
        </details>
      </section>
    </div>

    <aside class="side">
      <section class="card" aria-labelledby="example-preview-heading">
        <h3 id="example-preview-heading">{label('ui.review.preview', selected?.itemName ?? '')}</h3>
        {#if example}
          <pre class="example-summary"><span class="call">{example.call}</span>{#if example.requestBody}{'\n'}{example.requestBody}{/if}{#if example.answer}{'\n'}<span class="answer">{example.answer}</span>{/if}{#if example.responseBody}{'\n'}{example.responseBody}{/if}</pre>
          <details class="full">
            <summary>{label('ui.review.preview.full')}</summary>
            <pre class="example-full">{example.full}</pre>
          </details>
        {:else}
          <p class="hint">{label('ui.review.preview.none')}</p>
        {/if}
      </section>
      <section class="card why" aria-labelledby="why-heading">
        <h3 id="why-heading">{label('ui.review.why')}</h3>
        {#if selected}
          <ul class="short">
            <li>{#if selected.algorithm}<code>{selected.algorithm}</code>{': '}{/if}{techniqueLabel(labels, selected.technique)}</li>
            {#each valuesByOrigin(selected) as group (group.kind)}
              <li>{label('ui.review.valueFrom', group.fields.join(', '), label(`ui.origin.kind.${group.kind}`))}</li>
            {/each}
            {#each selected.notes as note, index (index)}
              <li class="note">{fieldOf(note.path)}{': '}{label(`ui.note.${note.reason}`)}</li>
            {/each}
            {#if selected.scenario}<li>{label('ui.review.scenario', selected.scenario.reference)}</li>{/if}
          </ul>
          <details class="all-values">
            <summary>{label('ui.review.values.all', selected.values.length)}</summary>
            <ul class="values">
              {#each selected.values as value (value.path)}
                <li>{value.path} = {value.value} ({value.originText})</li>
              {/each}
            </ul>
          </details>
        {/if}
        <h4>{label('ui.review.sources')}</h4>
        <ol class="sources">
          {#each ['contract', 'gherkin', 'dictionary', 'memory', 'generators', 'ai'] as source (source)}
            <li>{label(`ui.review.source.${source}`)}</li>
          {/each}
        </ol>
      </section>
    </aside>
  </div>

  <footer class="card delivery">
    <p id="pending" role="status"><strong>{label('ui.review.accepted', counts.accepted)}</strong>
      · {label('ui.review.rejected', counts.rejected)} · {label('ui.review.pending', counts.pending)}</p>
    <div class="actions">
      <button id="preview-open" type="button" onclick={onPreview}>{label('ui.preview.open')}</button>
      {#if proposal.approved}
        <a id="download" class="button" href={download}>{label('ui.download')}</a>
      {:else}
        <button id="approve" type="button" class="primary" onclick={onApprove}>{label('ui.approve')}</button>
      {/if}
      <span class="later">{label('ui.review.pullRequest.later')}</span>
    </div>
  </footer>
</section>

<style>
  h2, h3, h4 {
    margin: 0;
  }
  code {
    font-family: var(--mono);
    font-size: 0.85em;
  }
  .zone-header {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.6rem;
    margin-bottom: 0.75rem;
  }
  .protocol {
    background: var(--rest);
    color: #fff;
    font-family: var(--mono);
    font-size: 0.75rem;
    font-weight: 600;
    padding: 0.15rem 0.4rem;
  }
  .api {
    background: var(--soft);
    font-family: var(--mono);
    font-size: 0.8rem;
    padding: 0.15rem 0.4rem;
    margin-left: -0.6rem;
  }
  .zone-header h2 {
    font-size: 1.3rem;
  }
  .seed, .proposal-id {
    color: var(--muted);
    font-size: 0.8rem;
  }
  .filters {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem;
    margin-bottom: 1rem;
  }
  .filter {
    font: inherit;
    font-size: 0.85rem;
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0.3rem 0.8rem;
    cursor: pointer;
  }
  .filter[aria-pressed='true'] {
    background: var(--selected);
    border-color: var(--primary);
    font-weight: 600;
  }
  .filter-count {
    margin-left: 0.15rem;
  }
  .columns {
    display: grid;
    grid-template-columns: minmax(0, 2fr) minmax(16rem, 1fr);
    gap: 1rem;
    align-items: start;
  }
  .main, .side {
    display: grid;
    gap: 1rem;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1rem 1.25rem;
  }
  ul {
    list-style: none;
    margin: 0;
    padding: 0;
  }
  .row {
    display: grid;
    grid-template-columns: 1.3fr 1.2fr 0.9fr 0.9fr 0.45fr 1.15fr;
    gap: 0.75rem;
  }
  .row.heading {
    font-size: 0.72rem;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0 0.75rem 0.6rem;
    border-bottom: 1px solid var(--line);
    margin-bottom: 0.6rem;
  }
  #items {
    display: grid;
    gap: 0.6rem;
  }
  .item {
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.75rem;
    font-size: 0.9rem;
  }
  .item.selected {
    border-color: var(--primary);
    box-shadow: 0 0 0 1px var(--primary);
  }
  .item.accepted {
    background: var(--surface);
  }
  .item.rejected {
    background: var(--surface);
    border-style: dashed;
  }
  .item.rejected .example, .item.rejected .technique-cell {
    color: var(--muted);
    text-decoration: line-through;
  }
  .example {
    display: flex;
    flex-direction: column;
    align-items: flex-start;
    gap: 0.15rem;
  }
  .number {
    font-size: 0.75rem;
    color: var(--muted);
  }
  .operation {
    overflow-wrap: anywhere;
  }
  .item-name {
    font: inherit;
    text-align: left;
    background: none;
    border: none;
    padding: 0;
    color: var(--ink);
    cursor: pointer;
    overflow-wrap: anywhere;
  }
  .item-name:hover, .item-name[aria-pressed='true'] {
    text-decoration: underline;
  }
  .technique-cell {
    display: flex;
    flex-direction: column;
    gap: 0.15rem;
  }
  .algorithm {
    color: var(--muted);
    overflow-wrap: anywhere;
  }
  .origins {
    display: flex;
    flex-wrap: wrap;
    gap: 0.3rem;
    align-content: flex-start;
  }
  .origin {
    font-family: var(--mono);
    font-size: 0.75rem;
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0 0.45rem;
    background: var(--surface);
  }
  .origin.origin-reviewer {
    border-color: var(--primary);
    color: var(--primary);
  }
  .trace code {
    color: var(--primary);
    overflow-wrap: anywhere;
  }
  .score {
    font-family: var(--mono);
  }
  .decision {
    display: flex;
    flex-direction: column;
    gap: 0.3rem;
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.4rem;
    align-items: center;
  }
  button, .button {
    font: inherit;
    font-size: 0.85rem;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 4px;
    padding: 0.3rem 0.7rem;
    cursor: pointer;
    text-decoration: none;
  }
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border-color: var(--primary);
    font-weight: 600;
  }
  .danger {
    color: #fff;
    background: var(--rejected);
    border-color: var(--rejected);
    font-weight: 600;
  }
  button:disabled {
    opacity: 0.45;
    cursor: default;
  }
  .verdict {
    margin: 0;
    font-weight: 600;
  }
  .verdict.accepted {
    color: var(--accepted);
  }
  .verdict.accepted::before {
    content: '✓ ';
  }
  .verdict.rejected {
    color: var(--rejected);
  }
  .verdict.rejected::before {
    content: '✕ ';
  }
  .reason {
    margin: 0;
    font-size: 0.85rem;
    color: var(--muted);
  }
  .corrected {
    align-self: flex-start;
    font-size: 0.75rem;
    color: var(--primary);
    border: 1px solid var(--primary);
    border-radius: 999px;
    padding: 0 0.45rem;
  }
  .panel {
    grid-column: 1 / -1;
    display: grid;
    gap: 0.5rem;
    border-top: 1px solid var(--line);
    padding-top: 0.6rem;
  }
  .field {
    display: grid;
    grid-template-columns: minmax(10rem, 1fr) 2fr;
    gap: 0.5rem;
    align-items: center;
    font-size: 0.85rem;
  }
  .field label {
    overflow-wrap: anywhere;
  }
  .field.refused input, .field.refused input:focus, .field.refused input:focus-visible {
    border-color: var(--rejected);
    box-shadow: 0 0 0 1px var(--rejected);
    outline-color: var(--rejected);
  }
  .conformance {
    grid-column: 2;
    margin: 0;
    font-size: 0.8rem;
  }
  .conformance.conforms {
    color: var(--accepted);
  }
  .conformance.refused {
    color: var(--rejected);
    font-weight: 600;
  }
  .conformance.checking {
    color: var(--muted);
  }
  .field input {
    font-family: var(--mono);
    font-size: 0.85rem;
    padding: 0.3rem 0.5rem;
    border: 1px solid var(--line);
    border-radius: 4px;
  }
  .hint {
    color: var(--muted);
    margin: 0;
  }
  .notes .note {
    color: var(--ai);
  }
  .card h3 {
    font-size: 1rem;
    margin-bottom: 0.6rem;
  }
  .card h4 {
    font-size: 1rem;
    margin: 1rem 0 0.5rem;
  }
  #notices li, #uncovered li {
    font-size: 0.9rem;
    padding: 0.15rem 0;
  }
  .example-summary, .example-full {
    font-family: var(--mono);
    font-size: 0.8rem;
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.75rem;
    margin: 0;
    white-space: pre-wrap;
    overflow-wrap: anywhere;
  }
  .example-summary .call, .example-summary .answer {
    font-weight: 600;
  }
  details summary {
    cursor: pointer;
    font-size: 0.85rem;
    color: var(--primary);
    margin-top: 0.6rem;
  }
  details summary h3 {
    display: inline;
    color: var(--ink);
  }
  details.uncovered summary {
    margin-top: 0;
  }
  .class-subtitle {
    font-size: 0.8rem;
    color: var(--muted);
    overflow-wrap: anywhere;
  }
  .why .short, .why .values {
    list-style: disc;
    padding-left: 1.2rem;
    font-size: 0.88rem;
    display: grid;
    gap: 0.25rem;
    overflow-wrap: anywhere;
  }
  .why .short {
    margin-bottom: 0.25rem;
  }
  .why .short .note, .why .values .note {
    color: var(--ai);
  }
  .sources {
    padding-left: 1.2rem;
    font-size: 0.88rem;
    display: grid;
    gap: 0.25rem;
  }
  .delivery {
    margin-top: 1rem;
    display: flex;
    flex-wrap: wrap;
    justify-content: space-between;
    align-items: center;
    gap: 0.75rem;
  }
  .delivery p {
    margin: 0;
    color: var(--muted);
  }
  .delivery strong {
    color: var(--ink);
  }
  .delivery .primary, .delivery .button {
    padding: 0.55rem 1.1rem;
    font-size: 0.95rem;
  }
  .later {
    font-size: 0.85rem;
    color: var(--muted);
    border: 1px dashed var(--muted);
    border-radius: 4px;
    padding: 0.5rem 1rem;
  }
  .visually-hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
    white-space: nowrap;
  }
  @media (max-width: 960px) {
    .columns {
      grid-template-columns: 1fr;
    }
    .row {
      grid-template-columns: 1fr 1fr;
    }
    .row.heading {
      display: none;
    }
  }
</style>
