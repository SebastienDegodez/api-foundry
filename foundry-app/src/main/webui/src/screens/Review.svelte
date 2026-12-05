<script>
  // The Review screen (PRD §19, Revue des exemples; E5.1): the header of the
  // proposal (zone 1), the filters by technique (zone 2), the examples with
  // their technique, value origins, trace and decision (zone 3), the preview of
  // the selected example (zone 4), why it is there (zone 5) and the delivery
  // bar (zone 6). Accept, Correct and Reject each run one use case, the same
  // one as « foundry review accept | correct | reject » (E5.4). The editor of an
  // example asks Foundry at each keystroke what the contract says of the value
  // typed, shows the refusal under its field and blocks Accept while a value is
  // refused; zone 4 follows the values typed (E5.5). In zone 6, « Open PR »
  // leads to the preview, where the pull request opens (E1.5); without an
  // accepted example or a repository it is disabled and says why.
  // In zone 1, « Regenerate AI » sends the generation of this proposal again,
  // asking the AI about every gap instead of taking again what it already wrote
  // (E1.7, 2nd sentence); shown only when an example holds a value of the AI and
  // nothing of the proposal is decided nor approved yet.
  import { citation, techniqueLabel } from '../lib/labels.js';
  import { aiGenerated, automaticAcceptance, automaticMerge, automaticMergeLine, clockTime, confidenceOf, corrected, fieldOf, itemKey, latestDecisions, numbered, observedCallsText, originKinds, outsideContractFields, pullRequestUnavailable, shown, tally,
    techniqueFilters, techniqueSubtitle, valuesByOrigin } from '../lib/review.js';
  import { editedSummary, exampleSummaries } from '../lib/examples.js';
  import { asEdited, blocked, changes, CHECKING, latestOnly, verdictOf } from '../lib/editor.js';
  import { forgeName } from '../lib/context.js';

  let { proposal, decisions, label, labels, settings, language, focusItem, download, onDecide, onValidate,
    onApprove, onPreview, targets = null, targetsRefused = '', merge = null, withdrawal = null, onCancelAcceptance = () => {}, onOpenWithdrawal = () => {},
    onRegenerateAi = null } = $props();
  let regenerating = $state(false);

  async function regenerateAi() {
    regenerating = true;
    try {
      await onRegenerateAi();
    } finally {
      regenerating = false;
    }
  }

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
  // Zone 6: the pull request is opened from the preview, onto the first
  // repository the team space reaches unless the person picks another (E1.5).
  // Until the repositories are known, the button waits without a reason.
  let unavailable = $derived(targets ? pullRequestUnavailable(counts, targets) : null);
  let forge = $derived(forgeName(targets?.[0]?.forge ?? 'github'));
  // Zone 1: whether the team's rule accepts examples on its own (E4.3).
  let autoAccept = $derived(automaticAcceptance(proposal));
  let autoAcceptText = $derived(autoAccept === 'on'
    ? label('ui.review.autoAcceptOn', proposal.threshold)
    : label(autoAccept === 'paused' ? 'ui.review.autoAcceptPaused' : 'ui.review.autoAcceptOff'));
  // Zone 1 and under it: whether the team's rule merges the pull request on the
  // forge, and where the merge of this proposal's pull request stands (E4.3).
  let autoMerge = $derived(automaticMerge(merge));
  let mergeLine = $derived(automaticMergeLine(merge));
  let mergeText = $derived(!mergeLine ? '' : mergeLine.state === 'stopped'
    ? label(mergeLine.key, label(mergeLine.parameters[0]), mergeLine.parameters[1])
    : label(mergeLine.key, ...mergeLine.parameters));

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
      · <span id="auto-accept" class="auto-accept {autoAccept}">{autoAcceptText}</span>
      · <span id="auto-merge" class="auto-merge {autoMerge}">{label(autoMerge === 'on' ? 'ui.review.autoMergeOn'
        : 'ui.review.autoMergeOff')}</span></span>
    {#if onRegenerateAi}
      <button id="review-regenerate-ai" type="button" class="regenerate-ai" disabled={regenerating}
        title={label('ui.generate.regenerateAi.hint')} onclick={regenerateAi}>
        {label('ui.generate.regenerateAi')}
      </button>
    {/if}
  </header>

  {#if mergeLine}
    <p id="automatic-merge" class="automatic-merge {mergeLine.state}" role="status">{mergeText}
      {#if merge.address}<a href={merge.address} target="_blank" rel="noopener noreferrer">
        {label('ui.review.autoMerge.pullRequest')}</a>{/if}</p>
  {/if}

  {#if withdrawal}
    <p id="withdrawal" class="withdrawal" role="status">{label('ui.decision.withdrawalProposed')}
      <button type="button" onclick={onOpenWithdrawal}>{label('ui.decision.withdrawalOpen')}</button></p>
  {/if}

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
        {#if proposal.thresholdInvalid}
          <p class="threshold-invalid" role="alert">⚠ {label('ui.review.score.thresholdInvalid', proposal.threshold)}</p>
        {/if}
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
            <li id={itemKey(item)} class="row item {item.decision}" class:selected={itemKey(item) === itemKey(selected)}
              class:ai={aiGenerated(item)}>
              <div class="example">
                <span class="number">#{item.number}</span>
                <code class="operation">{item.operation}</code>
                <button type="button" class="item-name" aria-pressed={itemKey(item) === itemKey(selected)}
                  onclick={() => (selectedKey = itemKey(item))}>{item.itemName}</button>
                {#if aiGenerated(item)}
                  <span class="ai-generated">{label('ui.review.aiGenerated')}</span>
                {/if}
                {#if outsideContractFields(item).length > 0}
                  <span class="outside">⚠ {label('ui.review.outsideContract', outsideContractFields(item).join(', '))}</span>
                {/if}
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
                {#if item.scenario}<code>{item.scenario.reference}</code>{:else if item.observedCalls}<span
                  class="calls">{observedCallsText(label, item)}</span>{:else}<span aria-hidden="true">—</span>{/if}
              </div>
              <div class="score" class:below={confidenceOf(item).belowThreshold}>
                {#if confidenceOf(item).score}
                  <span class="score-value">{confidenceOf(item).score}</span>
                  {#if confidenceOf(item).belowThreshold}
                    <span class="below-threshold">{label('ui.review.score.below', proposal.threshold)}</span>
                  {/if}
                {:else}<span aria-hidden="true">—</span>{/if}
              </div>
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
                  <!-- Only an acceptance of the rule still standing: a withdrawn one is cancelled once (E4.3). -->
                  {#if item.decision === 'automatically_accepted'}
                    <button type="button" class="cancel-acceptance" title={label('ui.decision.cancelAcceptance.title')}
                      onclick={() => onCancelAcceptance(item)}>{label('ui.decision.cancelAcceptance')}</button>
                  {/if}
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
            {#if selected.observedCalls}<li>{label('ui.review.observedCalls.why', observedCallsText(label, selected))}</li>{/if}
          </ul>
          {@const confidence = confidenceOf(selected)}
          <section class="confidence" class:below={confidence.belowThreshold} aria-labelledby="confidence-heading">
            {#if confidence.score}
              <h4 id="confidence-heading">{label('ui.review.score.heading', confidence.score)}
                {#if confidence.belowThreshold}<span class="below-threshold">{label('ui.review.score.belowHeading',
                  proposal.threshold)}</span>{/if}</h4>
              <table class="shares">
                <caption class="visually-hidden">{label('ui.review.score.caption')}</caption>
                <tbody>
                  {#each confidence.shares as share (share.kind)}
                    <tr class="share share-{share.kind}">
                      <th scope="row"><span class="origin origin-{share.kind}">{label(`ui.origin.kind.${share.kind}`)}</span></th>
                      <td>{label('ui.review.score.share', share.values, share.weight)}</td>
                      <td class="contribution">{share.contribution}</td>
                    </tr>
                  {/each}
                </tbody>
              </table>
            {:else}
              <h4 id="confidence-heading">{label('ui.review.score.none')}</h4>
            {/if}
            <p class="weights">{label('ui.review.score.weights', proposal.weights, proposal.threshold)}</p>
          </section>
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
      · {label('ui.review.rejected', counts.rejected)} · {label('ui.review.pending', counts.pending)}
      {#if counts.withdrawn}· {label('ui.review.withdrawn', counts.withdrawn)}{/if}</p>
    <div class="actions">
      <button id="preview-open" type="button" onclick={onPreview}>{label('ui.preview.open')}</button>
      {#if proposal.approved}
        <a id="download" class="button" href={download} data-download>{label('ui.download')}</a>
      {:else}
        <button id="approve" type="button" onclick={onApprove}>{label('ui.approve')}</button>
      {/if}
      <button id="pull-request-open" type="button" class="primary" disabled={!targets || Boolean(targetsRefused) || Boolean(unavailable)}
        aria-describedby={unavailable ? 'pull-request-unavailable' : undefined}
        onclick={onPreview}>{label('ui.review.pullRequest.open', forge)}</button>
    </div>
    {#if targetsRefused}
      <p id="pull-request-unavailable" class="unavailable" role="alert">{targetsRefused}</p>
    {:else if unavailable}
      <p id="pull-request-unavailable" class="unavailable">{label(unavailable)}</p>
    {/if}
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
    gap: 0.6em;
    margin-bottom: 0.75em;
  }
  .protocol {
    background: var(--rest);
    color: var(--on-chip);
    font-family: var(--mono);
    font-size: 0.75em;
    font-weight: 600;
    padding: 0.15em 0.4em;
  }
  .api {
    background: var(--soft);
    font-family: var(--mono);
    font-size: 0.8em;
    padding: 0.15em 0.4em;
    margin-left: -0.6em;
  }
  .regenerate-ai {
    margin-left: auto;
    color: var(--ai);
    border-color: var(--ai);
    border-style: dashed;
    font-weight: 600;
  }
  .zone-header h2 {
    font-size: 1.3em;
  }
  .seed, .proposal-id {
    color: var(--muted);
    font-size: 0.8em;
  }
  .filters {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
    margin-bottom: 1em;
  }
  .filter {
    font: inherit;
    font-size: 0.85em;
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0.3em 0.8em;
    cursor: pointer;
  }
  .filter[aria-pressed='true'] {
    background: var(--selected);
    border-color: var(--primary);
    font-weight: 600;
  }
  .filter-count {
    margin-left: 0.15em;
  }
  .columns {
    display: grid;
    grid-template-columns: minmax(0, 2fr) minmax(16em, 1fr);
    gap: 1em;
    align-items: start;
  }
  .main, .side {
    display: grid;
    gap: 1em;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1em 1.25em;
  }
  ul {
    list-style: none;
    margin: 0;
    padding: 0;
  }
  .row {
    display: grid;
    grid-template-columns: 1.3fr 1.2fr 0.9fr 0.9fr 0.45fr 1.15fr;
    gap: 0.75em;
  }
  .row.heading {
    font-size: 0.72em;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0 0.75em 0.6em;
    border-bottom: 1px solid var(--line);
    margin-bottom: 0.6em;
  }
  #items {
    display: grid;
    gap: 0.6em;
  }
  .item {
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.75em;
    font-size: 0.9em;
  }
  .item.selected {
    border-color: var(--primary);
    box-shadow: 0 0 0 1px var(--primary);
  }
  .item.accepted, .item.automatically_accepted {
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
    gap: 0.15em;
  }
  .number {
    font-size: 0.75em;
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
    gap: 0.15em;
  }
  .algorithm {
    color: var(--muted);
    overflow-wrap: anywhere;
  }
  .origins {
    display: flex;
    flex-wrap: wrap;
    gap: 0.3em;
    align-content: flex-start;
  }
  .origin {
    font-family: var(--mono);
    font-size: 0.75em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0 0.45em;
    background: var(--surface);
  }
  .origin.origin-ai {
    border: 1px dashed var(--ai);
    color: var(--ai);
  }
  .item.ai {
    border: 1px dashed var(--ai);
  }
  .item.ai.selected {
    box-shadow: 0 0 0 1px var(--ai);
  }
  .ai-generated {
    font-size: 0.8em;
    font-weight: 600;
    color: var(--ai);
  }
  .ai-generated::before {
    content: '✧ ';
  }
  .origin.origin-reviewer {
    border-color: var(--primary);
    color: var(--primary);
  }
  .trace code {
    color: var(--primary);
    overflow-wrap: anywhere;
  }
  .example .outside {
    display: block;
    font-size: 0.8em;
    color: var(--ai);
  }
  .trace .calls {
    font-family: var(--mono);
    color: var(--primary);
  }
  .score {
    font-family: var(--mono);
    display: flex;
    flex-direction: column;
    gap: 0.15em;
  }
  .score.below .score-value, .confidence.below h4 {
    color: var(--ai);
  }
  .below-threshold {
    font-family: 'IBM Plex Sans', system-ui, sans-serif;
    font-size: 0.75em;
    font-weight: 600;
    color: var(--ai);
  }
  .confidence h4 {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 0.5em;
  }
  .shares {
    border-collapse: collapse;
    font-size: 0.88em;
    width: 100%;
  }
  .shares th, .shares td {
    text-align: left;
    padding: 0.2em 0.4em 0.2em 0;
    font-weight: normal;
  }
  .shares .contribution {
    font-family: var(--mono);
    text-align: right;
  }
  .auto-accept.on {
    color: var(--accepted);
  }
  .auto-accept.paused {
    color: var(--ai);
  }
  .auto-merge.on {
    color: var(--accepted);
  }
  .automatic-merge {
    margin: 0;
    padding: 0.5em 0.75em;
    border: 1px solid var(--line);
    border-left: 3px solid var(--ai);
    border-radius: 6px;
    background: var(--surface);
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
    align-items: center;
  }
  .automatic-merge.merged {
    border-left-color: var(--accepted);
  }
  .automatic-merge.stopped {
    border-left-color: var(--rejected);
  }
  .withdrawal {
    margin: 0;
    padding: 0.5em 0.75em;
    border: 1px solid var(--line);
    border-radius: 6px;
    background: var(--surface);
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
    align-items: center;
  }
  .cancel-acceptance {
    margin-top: 0.35em;
  }
  .threshold-invalid {
    margin: 0 0 0.75em;
    padding: 0.5em 0.75em;
    border: 1px dashed var(--ai);
    border-radius: 6px;
    color: var(--ai);
    font-size: 0.9em;
  }
  .origin.origin-masked {
    border: 1px dashed var(--ai);
    color: var(--ai);
  }
  .origin.origin-ai-skill {
    border: 1px dashed var(--ai);
    color: var(--ai);
  }
  .confidence .weights {
    font-size: 0.8em;
    color: var(--muted);
    margin: 0.4em 0 0;
  }
  .decision {
    display: flex;
    flex-direction: column;
    gap: 0.3em;
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.4em;
    align-items: center;
  }
  button, .button {
    font: inherit;
    font-size: 0.85em;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 4px;
    padding: 0.3em 0.7em;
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
    color: var(--on-chip);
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
  .verdict.accepted, .verdict.automatically_accepted {
    color: var(--accepted);
  }
  .verdict.accepted::before, .verdict.automatically_accepted::before {
    content: '✓ ';
  }
  .verdict.rejected {
    color: var(--rejected);
  }
  .verdict.rejected::before {
    content: '✕ ';
  }
  .verdict.withdrawn {
    color: var(--muted);
  }
  .verdict.withdrawn::before {
    content: '↩ ';
  }
  .reason {
    margin: 0;
    font-size: 0.85em;
    color: var(--muted);
  }
  .corrected {
    align-self: flex-start;
    font-size: 0.75em;
    color: var(--primary);
    border: 1px solid var(--primary);
    border-radius: 999px;
    padding: 0 0.45em;
  }
  .panel {
    grid-column: 1 / -1;
    display: grid;
    gap: 0.5em;
    border-top: 1px solid var(--line);
    padding-top: 0.6em;
  }
  .field {
    display: grid;
    grid-template-columns: minmax(10em, 1fr) 2fr;
    gap: 0.5em;
    align-items: center;
    font-size: 0.85em;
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
    font-size: 0.95em;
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
    font-size: 0.85em;
    padding: 0.3em 0.5em;
    border: 1px solid var(--line);
    border-radius: 4px;
    color: var(--ink);
    background: var(--soft);
  }
  .hint {
    color: var(--muted);
    margin: 0;
  }
  .notes .note {
    color: var(--ai);
  }
  .card h3 {
    font-size: 1em;
    margin-bottom: 0.6em;
  }
  .card h4 {
    font-size: 1em;
    margin: 1em 0 0.5em;
  }
  #notices li, #uncovered li {
    font-size: 0.9em;
    padding: 0.15em 0;
  }
  .example-summary, .example-full {
    font-family: var(--mono);
    font-size: 0.8em;
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.75em;
    margin: 0;
    white-space: pre-wrap;
    overflow-wrap: anywhere;
  }
  .example-summary .call, .example-summary .answer {
    font-weight: 600;
  }
  details summary {
    cursor: pointer;
    font-size: 0.85em;
    color: var(--primary);
    margin-top: 0.6em;
  }
  details summary h3 {
    display: inline;
    color: var(--ink);
  }
  details.uncovered summary {
    margin-top: 0;
  }
  .class-subtitle {
    font-size: 0.8em;
    color: var(--muted);
    overflow-wrap: anywhere;
  }
  .why .short, .why .values {
    list-style: disc;
    padding-left: 1.2em;
    font-size: 0.88em;
    display: grid;
    gap: 0.25em;
    overflow-wrap: anywhere;
  }
  .why .short {
    margin-bottom: 0.25em;
  }
  .why .short .note, .why .values .note {
    color: var(--ai);
  }
  .sources {
    padding-left: 1.2em;
    font-size: 0.88em;
    display: grid;
    gap: 0.25em;
  }
  .delivery {
    margin-top: 1em;
    display: flex;
    flex-wrap: wrap;
    justify-content: space-between;
    align-items: center;
    gap: 0.75em;
  }
  .delivery p {
    margin: 0;
    color: var(--muted);
  }
  .delivery strong {
    color: var(--ink);
  }
  .delivery button, .delivery .button {
    padding: 0.55em 1.1em;
    font-size: 0.95em;
  }
  .delivery button:disabled {
    opacity: 0.55;
    cursor: not-allowed;
  }
  .delivery .unavailable {
    flex-basis: 100%;
    text-align: right;
    font-size: 0.85em;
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
