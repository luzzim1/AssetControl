export function h(tag, attributes = {}, ...children) {
  const node = document.createElement(tag);

  for (const [key, value] of Object.entries(attributes)) {
    if (value === null || value === undefined || value === false) continue;
    if (key === 'class') node.className = value;
    else if (key.startsWith('on')) node.addEventListener(key.slice(2), value);
    else if (key === 'checked' || key === 'disabled' || key === 'selected' || key === 'required')
      node[key] = value;
    else if (key === 'value') node.value = value;
    else node.setAttribute(key, value === true ? '' : value);
  }
  for (const child of children.flat(Infinity))
    if (child !== null && child !== undefined && child !== false) node.append(child);

  return node;
}

const paths = {
  grid: '<rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/>',
  monitor: '<rect x="3" y="3" width="18" height="13" rx="2"/><path d="M8 21h8M12 16v5M3 12h18"/>',
  box: '<path d="m12 2 9 5v10l-9 5-9-5V7zM3 7l9 5 9-5M12 12v10M7.5 4.5l9 5"/>',
  people:
    '<circle cx="9" cy="7" r="3"/><path d="M3 21v-3a6 6 0 0 1 12 0v3M16 4a3 3 0 0 1 0 6M21 21v-3a6 6 0 0 0-4-5.65"/>',
  building:
    '<path d="M3 21h18M5 21V3h14v18M9 7h1M14 7h1M9 11h1M14 11h1M9 15h1M14 15h1M10 21v-3h4v3"/>',
  tag: '<path d="M20 13 11 22 2 13V3h10l9 9a1 1 0 0 1-1 1Z"/><circle cx="7" cy="8" r="1"/>',
  transfer: '<path d="M4 7h16m-4-4 4 4-4 4M20 17H4m4-4-4 4 4 4"/>',
  tool: '<path d="M14.5 6.5a5 5 0 0 0-6.6 6.6l-5.1 5.1a2 2 0 0 0 3 3l5.1-5.1a5 5 0 0 0 6.6-6.6l-3 3-3-3 3-3Z"/>',
  shield: '<path d="m12 2 9 4v6c0 5-9 10-9 10S3 17 3 12V6zM8 12l3 3 5-6"/>',
  audit:
    '<rect x="5" y="4" width="14" height="18" rx="2"/><path d="M9 2h6v4H9zM9 11h6M9 15h6M9 19h4"/>',
  search: '<circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 5 5"/>',
  chevron: '<path d="m9 5 7 7-7 7"/>',
  down: '<path d="m6 9 6 6 6-6"/>',
  left: '<path d="m15 5-7 7 7 7"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  check: '<path d="m5 12 4 4L19 6"/>',
  checkcircle: '<circle cx="12" cy="12" r="9"/><path d="m8 12 3 3 5-6"/>',
  calendar: '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M16 3v4M8 3v4M3 11h18"/>',
  logout: '<path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4M15 17l5-5-5-5M8 12h12"/>',
  arrow: '<path d="M5 12h14m-5-5 5 5-5 5"/>',
  close: '<path d="m6 6 12 12M6 18 18 6"/>',
  edit: '<path d="m16 3 5 5L9 20l-6 1 1-6zM13 6l5 5"/>',
  eye: '<path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12Z"/><circle cx="12" cy="12" r="3"/>',
  clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
  lock: '<rect x="5" y="10" width="14" height="11" rx="2"/><path d="M8 10V7a4 4 0 0 1 8 0v3M12 15v2"/>',
  filter: '<path d="M3 4h18l-7 8v7l-4 2v-9z"/>',
  menu: '<path d="M4 6h16M4 12h16M4 18h16"/>',
  help: '<circle cx="12" cy="12" r="9"/><path d="M9.1 9a3 3 0 0 1 5.8 1c0 2-3 2-3 4M12 17h.01"/>',
  archive: '<rect x="3" y="3" width="18" height="5" rx="1"/><path d="M5 8v13h14V8M10 12h4"/>',
};

export function icon(name) {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');

  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('class', 'icon');
  svg.setAttribute('aria-hidden', 'true');
  svg.innerHTML = paths[name] || paths.box; // Only trusted constant SVG paths; never user content.

  return svg;
}

export const labels = {
  Available: 'Disponível',
  InUse: 'Em uso',
  InMaintenance: 'Em manutenção',
  Retired: 'Baixado',
  Open: 'Em aberto',
  Completed: 'Concluída',
  Cancelled: 'Cancelada',
  Administrator: 'Administrador',
  Technician: 'Técnico',
  Employee: 'Colaborador',
  Assignment: 'Entrega',
  Return: 'Devolução',
  Transfer: 'Transferência',
  Retirement: 'Baixa',
  Corrective: 'Corretiva',
  Preventive: 'Preventiva',
  Create: 'Cadastro',
  Update: 'Atualização',
  Login: 'Login',
  Logout: 'Logout',
  ChangePassword: 'Senha alterada',
  UpdateAccess: 'Acesso alterado',
  ProvisionAdministrator: 'Administrador provisionado',
  Complete: 'Conclusão',
  Cancel: 'Cancelamento',
  Asset: 'Equipamento',
  User: 'Usuário',
  Department: 'Departamento',
  Category: 'Categoria',
  Maintenance: 'Manutenção',
};

export const badge = (status) => h('span', { class: `badge ${status}` }, labels[status] || status);

export const activeBadge = (active) =>
  h('span', { class: `badge ${active ? 'active' : 'inactive'}` }, active ? 'Ativo' : 'Inativo');

export const date = (value) =>
  value
    ? new Intl.DateTimeFormat('pt-BR', {
        dateStyle: 'short',
        timeZone: 'America/Sao_Paulo',
      }).format(new Date(value.length === 10 ? `${value}T12:00:00Z` : value))
    : '—';

export const datetime = (value) =>
  new Intl.DateTimeFormat('pt-BR', {
    dateStyle: 'short',
    timeStyle: 'short',
    timeZone: 'America/Sao_Paulo',
  }).format(new Date(value));

export const money = (value) =>
  new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(value);

export function button(text, name, onClick, kind = '') {
  return h(
    'button',
    { class: `btn ${kind}`, type: 'button', onclick: onClick },
    name && icon(name),
    text,
  );
}

export function iconButton(name, title, onClick) {
  return h(
    'button',
    { class: 'icon-btn', title, 'aria-label': title, type: 'button', onclick: onClick },
    icon(name),
  );
}

export function toast(message, isError = false) {
  const node = h(
    'div',
    { class: `toast ${isError ? 'error' : ''}`, role: isError ? 'alert' : 'status' },
    message,
  );

  document.querySelector('#toasts').append(node);
  setTimeout(() => node.remove(), 6000);
}

export function empty(
  title = 'Nenhum registro por aqui',
  description = 'Os registros cadastrados aparecerão aqui.',
  name = 'box',
) {
  return h('div', { class: 'empty' }, icon(name), h('h3', {}, title), h('p', {}, description));
}

export const loading = () =>
  h('div', { class: 'loading', role: 'status' }, 'Carregando informações…');

export function heading(title, subtitle, actions = []) {
  return h(
    'div',
    { class: 'page-heading' },
    h(
      'div',
      {},
      h('div', { class: 'eyebrow' }, 'Visão geral / Gestão de TI'),
      h('h1', {}, title),
      h('p', {}, subtitle),
    ),
    h('div', { class: 'heading-actions' }, actions),
  );
}

export function panel(title, subtitle, content, action = null) {
  return h(
    'section',
    { class: 'panel' },
    h(
      'div',
      { class: 'panel-head' },
      h('div', {}, h('h2', {}, title), subtitle && h('p', {}, subtitle)),
      action,
    ),
    content,
  );
}

export function table(headers, rows) {
  return h(
    'div',
    { class: 'table-scroll' },
    h(
      'table',
      {},
      h(
        'thead',
        {},
        h(
          'tr',
          {},
          headers.map((x) => h('th', { scope: 'col' }, x)),
        ),
      ),
      h(
        'tbody',
        {},
        rows.map((row) =>
          h(
            'tr',
            {},
            row.map((cell) => h('td', {}, cell ?? '—')),
          ),
        ),
      ),
    ),
  );
}

export function pagination(result, change) {
  const pages = Math.max(1, Math.ceil(result.total / result.pageSize));

  return h(
    'div',
    { class: 'pagination' },
    h(
      'span',
      {},
      result.total
        ? `${(result.pageNumber - 1) * result.pageSize + 1}–${Math.min(result.pageNumber * result.pageSize, result.total)} de ${result.total} registros`
        : '0 registros',
    ),
    h(
      'div',
      { class: 'page-controls' },
      h('span', {}, `Página ${result.pageNumber} de ${pages}`),
      h(
        'button',
        {
          disabled: result.pageNumber <= 1,
          'aria-label': 'Página anterior',
          onclick: () => change(result.pageNumber - 1),
        },
        icon('left'),
      ),
      h('span', { class: 'page-number' }, String(result.pageNumber).padStart(2, '0')),
      h(
        'button',
        {
          disabled: result.pageNumber >= pages,
          'aria-label': 'Próxima página',
          onclick: () => change(result.pageNumber + 1),
        },
        icon('chevron'),
      ),
    ),
  );
}

export function inputField(
  name,
  label,
  value = '',
  { type = 'text', required = true, choices, full = false, ...attrs } = {},
) {
  let input;

  if (choices)
    input = h(
      'select',
      { name, required, ...attrs },
      choices.map((x) =>
        h('option', { value: x.id, selected: String(x.id) === String(value) }, x.name),
      ),
    );
  else if (type === 'textarea')
    input = h('textarea', { name, required, maxlength: 2000, ...attrs }, value || '');
  else
    input = h('input', {
      name,
      type,
      value: type === 'checkbox' ? undefined : (value ?? ''),
      checked: type === 'checkbox' && value,
      required: type === 'checkbox' ? false : required,
      ...attrs,
    });

  return h(
    'label',
    { class: `field ${full ? 'full' : ''} ${type === 'checkbox' ? 'checkbox' : ''}` },
    type !== 'checkbox' && h('span', {}, label),
    input,
    type === 'checkbox' && label,
  );
}

export function dialog(title, content, footer = null) {
  const node = h(
    'dialog',
    { 'aria-label': title },
    h(
      'div',
      { class: 'dialog-head' },
      h('h2', {}, title),
      iconButton('close', 'Fechar janela', () => node.close()),
    ),
    h('div', { class: 'dialog-body' }, content),
    footer,
  );

  node.addEventListener('click', (event) => {
    if (event.target === node) {
      const rect = node.getBoundingClientRect();

      if (
        event.clientX < rect.left ||
        event.clientX > rect.right ||
        event.clientY < rect.top ||
        event.clientY > rect.bottom
      )
        node.close();
    }
  });
  node.addEventListener('close', () => node.remove());
  document.body.append(node);
  node.showModal();

  return node;
}

export function formDialog(title, fields, submit, { submitText = 'Salvar alterações', hint } = {}) {
  const error = h('div', { class: 'error', role: 'alert', hidden: true });
  const form = h(
    'form',
    {},
    error,
    h('div', { class: 'form-grid' }, fields),
    hint && h('p', { class: 'hint', style: 'margin-top:20px' }, hint),
  );
  const save = h('button', { class: 'btn primary', type: 'submit' }, icon('check'), submitText);
  const modal = dialog(title, form);
  const foot = h(
    'div',
    { class: 'dialog-foot' },
    button('Cancelar', null, () => modal.close()),
    save,
  );

  form.append(foot);
  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    save.disabled = true;
    error.hidden = true;

    const data = Object.fromEntries(new FormData(form));

    for (const checkbox of form.querySelectorAll('[type=checkbox]'))
      data[checkbox.name] = checkbox.checked;

    try {
      await submit(data);

      modal.close();
    } catch (e) {
      error.textContent = e.message;
      error.hidden = false;
      error.scrollIntoView({ block: 'nearest' });
    } finally {
      save.disabled = false;
    }
  });

  return modal;
}

export function assetCell(asset, click) {
  return h(
    'div',
    { class: 'asset-cell' },
    h('span', { class: 'device-thumb' }, icon('monitor')),
    h(
      'div',
      {},
      h(
        click ? 'button' : 'strong',
        { class: 'cell-title', onclick: click, type: click ? 'button' : null },
        asset.name || asset.asset,
      ),
      h('span', { class: 'cell-sub' }, asset.model || asset.assetCode || asset.code),
    ),
  );
}

export const linkAction = (text, hash) =>
  h('a', { class: 'link-btn', href: `#${hash}` }, text, icon('arrow'));
