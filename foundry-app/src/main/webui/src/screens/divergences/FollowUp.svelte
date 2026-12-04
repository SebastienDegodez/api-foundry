<script>
  // Zone 5 of the divergence detail, « Who is right? » (PRD §19; E2.10, E2.6,
  // principle 1): the person picks one divergence of the operation and says the
  // contract is outdated — Foundry previews the minimal update of the contract
  // as a pull request she opens — or the implementation looks wrong — Foundry
  // proposes Microcks' test of the operation and changes nothing; or she
  // ignores the divergence's rule for this API. Each choice is journaled under
  // her name by Foundry; Foundry never judges the implementation itself.
  import { placeText } from '../../lib/divergences.js';
  import { DECISIONS, contractUpdatePath, decidedText, followUpOf, reference, stateText,
    testProposalPath } from '../../lib/followUp.js';

  let { api, label, operation, followUps, onAnswered, onPreview, onRefusal } = $props();

  let chosen = $state(0);
  let choice = $state('contract-outdated');
  let proposal = $state(null);
  let busy = $state(false);
  let divergence = $derived(operation.divergences[chosen] ?? operation.divergences[0]);
  let followUp = $derived(followUpOf(followUps, operation, divergence));

  async function decide(decision) {
    const answered = await api.post(DECISIONS, { ...reference(operation, divergence), choice: decision });
    onAnswered(answered);
  }

  async function follow() {
    busy = true;
    proposal = null;
    try {
      await decide(choice);
      if (choice === 'contract-outdated') {
        onPreview(await api.ask(contractUpdatePath(operation)));
      } else {
        proposal = await api.ask(testProposalPath(operation));
      }
    } catch (error) {
      onRefusal(error.message);
    } finally {
      busy = false;
    }
  }

  async function ignore() {
    busy = true;
    proposal = null;
    try {
      await decide('rule-ignored');
    } catch (error) {
      onRefusal(error.message);
    } finally {
      busy = false;
    }
  }
</script>

<section id="who-is-right" class="who-is-right" aria-labelledby="who-is-right-title">
  <h3 id="who-is-right-title">{label('ui.followUp.heading')}</h3>
  <p class="intro">{label('ui.followUp.intro')}</p>
  <div class="divergence">
    <label for="follow-up-divergence">{label('ui.followUp.divergence')}</label>
    <select id="follow-up-divergence" bind:value={chosen} onchange={() => (proposal = null)}>
      {#each operation.divergences as listed, index (index)}
        <option value={index}>{placeText(listed)}</option>
      {/each}
    </select>
    {#if followUp}<span class="state">{stateText(label, followUp)}</span>{/if}
  </div>
  <fieldset>
    <legend class="hidden">{label('ui.followUp.heading')}</legend>
    <label class="choice" class:checked={choice === 'contract-outdated'}>
      <input type="radio" name="follow-up-choice" value="contract-outdated" bind:group={choice}
        aria-describedby="choice-contract-hint" />
      <span><strong>{label('ui.followUp.contractOutdated')}</strong>
        <span id="choice-contract-hint" class="hint">{label('ui.followUp.contractOutdated.hint')}</span></span>
    </label>
    <label class="choice" class:checked={choice === 'implementation-suspect'}>
      <input type="radio" name="follow-up-choice" value="implementation-suspect" bind:group={choice}
        aria-describedby="choice-implementation-hint" />
      <span><strong>{label('ui.followUp.implementationSuspect')}</strong>
        <span id="choice-implementation-hint" class="hint">{label('ui.followUp.implementationSuspect.hint')}</span></span>
    </label>
  </fieldset>
  <div class="actions">
    <button type="button" class="primary" disabled={busy} onclick={follow}>
      {label(choice === 'contract-outdated' ? 'ui.followUp.createPr' : 'ui.followUp.proposeTest')}</button>
    <button type="button" disabled={busy} onclick={ignore}>{label('ui.followUp.ignoreRule')}</button>
  </div>
  {#if decidedText(label, followUp)}
    <p class="decided" role="status">{decidedText(label, followUp)}</p>
  {/if}
  {#if proposal}
    <section id="microcks-test" class="microcks-test" aria-labelledby="microcks-test-title">
      <h4 id="microcks-test-title">{label('ui.followUp.test.heading', proposal.operation)}</h4>
      <p class="chips"><span class="chip">{label('ui.followUp.test.service', proposal.service)}</span></p>
      <p><a href={proposal.address} target="_blank" rel="noopener noreferrer">{label('ui.followUp.test.link',
        proposal.operation)}</a></p>
      <p class="hint">{label('ui.followUp.test.unchanged')}</p>
    </section>
  {/if}
</section>

<style>
  .who-is-right {
    border-top: 1px solid var(--line);
    margin-top: 1.25em;
    padding-top: 1em;
  }
  h3 {
    margin: 0;
    font-size: 1.1em;
  }
  h4 {
    margin: 0 0 0.25em;
  }
  .intro, .hint {
    color: var(--muted);
    margin: 0.15em 0 0;
  }
  .divergence {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5em;
    margin: 0.75em 0;
  }
  select {
    font: inherit;
    font-family: var(--mono);
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.3em 0.5em;
    max-width: 100%;
  }
  .state {
    color: var(--muted);
  }
  fieldset {
    border: 0;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.5em;
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
  }
  .choice {
    display: flex;
    gap: 0.75em;
    align-items: flex-start;
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.75em 1em;
    background: var(--surface);
    cursor: pointer;
  }
  .choice.checked {
    background: var(--selected);
    border-color: var(--primary);
  }
  .choice .hint {
    display: block;
    font-size: 0.9em;
  }
  input[type='radio'] {
    margin-top: 0.25em;
    accent-color: var(--primary);
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
    margin-top: 0.75em;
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
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border-color: var(--primary);
  }
  button:disabled {
    opacity: 0.7;
    cursor: default;
  }
  .decided {
    margin: 0.75em 0 0;
    color: var(--muted);
  }
  .microcks-test {
    margin-top: 0.75em;
    padding: 0.75em 1em;
    border: 1px solid var(--line);
    border-radius: 6px;
    background: var(--soft);
  }
  .chips {
    margin: 0.25em 0;
  }
  .chip {
    display: inline-block;
    border: 1px solid var(--line);
    border-radius: 999px;
    padding: 0.1em 0.6em;
    font-size: 0.9em;
  }
  a {
    color: var(--primary);
    font-weight: 600;
  }
</style>
