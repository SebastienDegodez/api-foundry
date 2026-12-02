// What a Microcks extension adds to Microcks' UI (E5.6): one « Foundry » entry
// in its vertical navigation that loads <microcks-foundry> from Foundry and
// mounts it in Microcks' content area, with Foundry's address and the host's
// name (host="microcks", as the mock-up writes the element). Microcks has no
// extension point loading another application's module, so the integration
// journeys inject this script into the real Microcks page. It gives the
// element nothing else: the session (window.keycloak), the theme (body.dark)
// and the page stay Microcks' own.
foundry => {
  const list = document.querySelector('.nav-pf-vertical .list-group');
  const entry = document.createElement('li');
  entry.className = 'list-group-item';
  entry.innerHTML = '<a href="#/foundry"><span class="fa fa-flask"></span>'
    + '<span class="list-group-item-value">Foundry</span></a>';
  list.appendChild(entry);
  entry.querySelector('a').addEventListener('click', async event => {
    event.preventDefault();
    list.querySelectorAll('.list-group-item').forEach(item => item.classList.remove('active'));
    entry.classList.add('active');
    await import(`${foundry}/component/microcks-foundry.js`);
    const content = document.querySelector('.container-pf-nav-pf-vertical');
    [...content.children].forEach(page => { page.style.display = 'none'; });
    const module = document.createElement('microcks-foundry');
    module.setAttribute('base', foundry);
    module.setAttribute('host', 'microcks');
    content.appendChild(module);
  });
}
