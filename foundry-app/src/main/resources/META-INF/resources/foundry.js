// Web page of stories #23, #10 and #83: load a contract, generate its examples,
// show the notices of the design (an operation without declared error, a stream
// the contract does not describe), accept them, approve the proposal and
// download the ZIP. No business rule here: every decision is the HTTP
// resources'.
const contractInput = document.getElementById('contract');
const generateButton = document.getElementById('generate');
const overview = document.getElementById('overview');
const review = document.getElementById('review');
const items = document.getElementById('items');
const notices = document.getElementById('notices');
const pending = document.getElementById('pending');
const approveButton = document.getElementById('approve');
const downloadLink = document.getElementById('download');
const refusal = document.getElementById('refusal');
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
  notices.replaceChildren(...proposal.notices.map(notice => {
    const line = document.createElement('li');
    line.textContent = `${notice.operation}: ${notice.message}`;
    return line;
  }));
  pending.textContent = `${proposal.pendingCount} pending`;
  downloadLink.hidden = !proposal.approved;
  downloadLink.href = proposal.approved ? `/api/proposals/${encodeURIComponent(proposalId)}/archive` : '';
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
