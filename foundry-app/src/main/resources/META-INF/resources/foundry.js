// Web page of stories #23, #32, #16 and #55: show the caller's team space, load a contract,
// generate its nominal examples, show each value with its origin, accept them, approve
// the proposal and download the ZIP. No business rule here: every decision is the
// HTTP resources'.
const contractInput = document.getElementById('contract');
const generateButton = document.getElementById('generate');
const overview = document.getElementById('overview');
const review = document.getElementById('review');
const items = document.getElementById('items');
const pending = document.getElementById('pending');
const approveButton = document.getElementById('approve');
const downloadLink = document.getElementById('download');
const refusal = document.getElementById('refusal');
const teamSpace = document.getElementById('team-space');
const noteTexts = { NoRequiredField: 'no required field, written {}' };
const proposalNotes = document.getElementById('proposal-notes');
const proposalNoteTexts = {
  UnusedDictionary: ([dictionary, field]) => `dictionary ${dictionary} unused: no field ${field} in the contract`
};
let proposalId = null;

async function askFoundry(url, options) {
  const response = await fetch(url, Object.assign({ headers: { Accept: 'application/json' } }, options));
  const body = await response.json();
  if (!response.ok) {
    throw new Error(body.message || response.statusText);
  }
  refusal.textContent = '';
  return body;
}

function contractForm() {
  const form = new FormData();
  form.append('contract', contractInput.files[0]);
  return form;
}

function show(proposal) {
  proposalId = proposal.proposalId;
  review.hidden = false;
  items.replaceChildren(...proposal.items.map(item => {
    const line = document.createElement('li');
    const name = document.createElement('span');
    name.textContent = `${item.operation} · ${item.itemName} (${item.technique})`;
    line.append(name);
    line.append(provenance(item));
    if (item.decision === 'pending') {
      const accept = document.createElement('button');
      accept.type = 'button';
      accept.textContent = 'Accept';
      accept.addEventListener('click', () => decide(item));
      line.append(accept);
    } else {
      const decision = document.createElement('span');
      decision.className = 'decision';
      decision.textContent = item.decision;
      line.append(decision);
    }
    return line;
  }));
  proposalNotes.replaceChildren(...proposal.notes.map(note => {
    const line = document.createElement('li');
    line.className = 'note';
    const text = proposalNoteTexts[note.reason];
    line.textContent = text ? text(note.parameters) : `${note.reason}: ${note.parameters.join(', ')}`;
    return line;
  }));
  pending.textContent = `${proposal.pendingCount} pending`;
  downloadLink.hidden = !proposal.approved;
  downloadLink.href = proposal.approved ? `/api/proposals/${encodeURIComponent(proposalId)}/archive` : '';
}

// Why this example: each value with its origin, and the notes on its values.
function provenance(item) {
  const list = document.createElement('ul');
  list.className = 'values';
  list.append(...item.values.map(value => {
    const line = document.createElement('li');
    line.textContent = `${value.path} = ${value.value} (${value.origin})`;
    return line;
  }), ...item.notes.map(note => {
    const line = document.createElement('li');
    line.className = 'note';
    line.textContent = `${note.path}: ${noteTexts[note.reason] || note.reason}`;
    return line;
  }));
  return list;
}

function report(error) {
  refusal.textContent = error.message;
}

async function decide(item) {
  try {
    show(await askFoundry(`/api/proposals/${encodeURIComponent(proposalId)}/items/accept`, {
      method: 'POST',
      headers: { Accept: 'application/json', 'Content-Type': 'application/json' },
      body: JSON.stringify({ operation: item.operation, itemName: item.itemName })
    }));
  } catch (error) {
    report(error);
  }
}

contractInput.addEventListener('change', async () => {
  generateButton.disabled = true;
  review.hidden = true;
  try {
    const contract = await askFoundry('/api/contracts', { method: 'POST', body: contractForm() });
    overview.textContent = `${contract.apiName} ${contract.apiVersion}: ${contract.operations.length} operations`;
    generateButton.disabled = false;
  } catch (error) {
    overview.textContent = '';
    report(error);
  }
});

generateButton.addEventListener('click', async () => {
  try {
    show(await askFoundry('/api/proposals', { method: 'POST', body: contractForm() }));
  } catch (error) {
    report(error);
  }
});

approveButton.addEventListener('click', async () => {
  try {
    show(await askFoundry(`/api/proposals/${encodeURIComponent(proposalId)}/approval`, { method: 'POST' }));
  } catch (error) {
    report(error);
  }
});

(async () => {
  try {
    const settings = await askFoundry('/api/team-space');
    teamSpace.textContent = `Team space: ${settings.teamSpace} · seed ${settings.seed ?? '—'} · ${settings.examples} examples`;
  } catch (error) {
    report(error);
  }
})();
