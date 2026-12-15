import { api } from './api.js';
import { loginPage, user, manager, brand, clearSession, logout, restoreSession } from './auth.js';
import {
  h,
  icon,
  iconButton,
  button,
  labels,
  dialog,
  inputField,
  formDialog,
  toast,
  loading,
} from './ui.js';
import { dashboardPage } from './pages/dashboard.js';
import { assetsPage } from './pages/assets.js';
import { directoryPage } from './pages/directories.js';
import { operationsPage } from './pages/operations.js';
import { usersPage } from './pages/users.js';

const app = document.querySelector('#app');
let content,
  shell,
  routeGeneration = 0,
  shellEvents;
const titles = {
  dashboard: 'Dashboard',
  assets: 'Equipamentos',
  categories: 'Categorias',
  departments: 'Departamentos',
  employees: 'Colaboradores',
  movements: 'Movimentações',
  maintenances: 'Manutenções',
  users: 'Usuários',
  'audit-logs': 'Auditoria',
};

function showLogin(message) {
  routeGeneration++;
  shellEvents?.abort();
  document.title = 'Entrar · AssetControl';
  document.querySelectorAll('dialog').forEach((x) => x.close());
  app.replaceChildren(loginPage(message));
}

function profile() {
  const modal = dialog(
    'Minha conta',
    h(
      'div',
      {},
      h('h3', {}, user().name),
      h(
        'p',
        { class: 'hint', style: 'margin:10px 0 24px' },
        `${user().email} · ${labels[user().role]}`,
      ),
      button('Alterar senha', 'lock', () => {
        formDialog(
          'Alterar minha senha',
          [
            inputField('currentPassword', 'Senha atual', '', {
              type: 'password',
              autocomplete: 'current-password',
              full: true,
            }),
            inputField('newPassword', 'Nova senha', '', {
              type: 'password',
              autocomplete: 'new-password',
              minlength: 12,
              maxlength: 128,
              full: true,
            }),
          ],
          async (data) => {
            await api('auth/password', { method: 'PUT', body: data });

            clearSession();
            showLogin('Senha alterada. Entre novamente com a nova senha.');
          },
          {
            submitText: 'Alterar senha',
            hint: 'Use pelo menos 12 caracteres, com maiúscula, minúscula, número e símbolo. A alteração encerra todas as suas sessões.',
          },
        );
      }),
      h(
        'div',
        { style: 'margin-top:12px' },
        button(
          'Sair da plataforma',
          'logout',
          async () => {
            try {
              await logout();

              modal.close();
            } catch (e) {
              toast(e.message, true);
            }
          },
          'danger',
        ),
      ),
    ),
  );
}

function buildShell() {
  shellEvents?.abort();
  shellEvents = new AbortController();

  const nav = (route, name) =>
    h(
      'a',
      { class: 'nav-link', href: `#${route}`, 'data-route': route },
      icon(name),
      titles[route],
    );
  const sidebar = h(
    'aside',
    { class: 'sidebar', id: 'sidebar-navigation', 'aria-label': 'Navegação principal' },
    brand(),
    h(
      'div',
      { class: 'workspace' },
      h('span', { class: 'workspace-icon' }, icon('building')),
      h('div', {}, 'Minha organização', h('small', {}, 'Gestão de ativos de TI')),
    ),
    h(
      'nav',
      {},
      h('div', { class: 'nav-label' }, 'PRINCIPAL'),
      manager() && nav('dashboard', 'grid'),
      nav('assets', 'monitor'),
      manager() && [
        h('div', { class: 'nav-label' }, 'GESTÃO'),
        nav('employees', 'people'),
        nav('departments', 'building'),
        nav('categories', 'tag'),
        h('div', { class: 'nav-label' }, 'ACOMPANHAMENTO'),
        nav('movements', 'transfer'),
        nav('maintenances', 'tool'),
      ],
      user().role === 'Administrator' && [
        h('div', { class: 'nav-label' }, 'ADMINISTRAÇÃO'),
        nav('users', 'shield'),
        nav('audit-logs', 'audit'),
      ],
    ),
    h(
      'div',
      { class: 'sidebar-bottom' },
      h(
        'div',
        { class: 'help-card' },
        icon('help'),
        h('h3', { style: 'font-size:11px' }, 'Tudo conectado.'),
        h('p', {}, 'Seu inventário, suas pessoas e cada movimentação em um só lugar.'),
        h('a', { class: 'link-btn', href: '#assets' }, 'Explorar equipamentos', icon('arrow')),
      ),
      h('div', { class: 'sidebar-version' }, h('span', {}, 'AssetControl'), h('span', {}, 'v1.0')),
    ),
  );
  const breadcrumb = h('strong', { id: 'breadcrumb-current' }, 'Dashboard');
  const globalSearch = h('input', {
    placeholder: 'Buscar equipamento…',
    'aria-label': 'Buscar equipamento',
  });
  const searchForm = h(
    'form',
    { class: 'global-search' },
    icon('search'),
    globalSearch,
    h('span', { class: 'keyboard' }, '↵'),
  );

  searchForm.addEventListener('submit', (e) => {
    e.preventDefault();
    location.hash = `assets?search=${encodeURIComponent(globalSearch.value)}`;
  });
  content = h('main', { class: 'content', id: 'main-content', tabindex: '-1' });

  const menu = iconButton('menu', 'Abrir menu de navegação', () =>
    setMenu(!shell.classList.contains('menu-open')),
  );

  menu.setAttribute('aria-controls', 'sidebar-navigation');

  const mobile = window.matchMedia('(max-width:680px)');

  function setMenu(open) {
    shell.classList.toggle('menu-open', open);
    sidebar.inert = mobile.matches && !open;
    menu.setAttribute('aria-expanded', String(open));
  }
  mobile.addEventListener('change', () => setMenu(false), { signal: shellEvents.signal });
  document.addEventListener(
    'keydown',
    (event) => {
      if (event.key === 'Escape' && shell.classList.contains('menu-open')) {
        setMenu(false);
        menu.focus();
      }
    },
    { signal: shellEvents.signal },
  );
  shell = h(
    'div',
    { class: 'shell' },
    h(
      'a',
      {
        class: 'skip-link',
        href: '#main-content',
        onclick: (event) => {
          event.preventDefault();
          content.focus();
        },
      },
      'Ir para o conteúdo',
    ),
    sidebar,
    h(
      'div',
      { class: 'main' },
      h(
        'header',
        { class: 'topbar' },
        h('div', { class: 'mobile-menu' }, menu),
        h(
          'div',
          { class: 'breadcrumb' },
          icon('grid'),
          'Workspace',
          h('span', {}, '/'),
          breadcrumb,
        ),
        h(
          'div',
          { class: 'topbar-right' },
          searchForm,
          h('span', { class: 'top-divider' }),
          h(
            'button',
            { class: 'profile', onclick: profile, 'aria-label': 'Minha conta' },
            h(
              'span',
              { class: 'avatar' },
              user()
                .name.split(' ')
                .slice(0, 2)
                .map((x) => x[0])
                .join('')
                .toUpperCase(),
            ),
            h(
              'div',
              {},
              h('div', { class: 'profile-name' }, user().name),
              h('div', { class: 'profile-role' }, labels[user().role]),
            ),
            icon('down'),
          ),
        ),
      ),
      content,
    ),
  );
  sidebar.addEventListener('click', (event) => {
    if (event.target.closest('a')) setMenu(false);
  });
  setMenu(false);
  app.replaceChildren(shell);
}

async function route() {
  if (!user()) return;

  const generation = ++routeGeneration;
  const [raw = '', search = ''] = location.hash.slice(1).split('?');
  const page = titles[raw] ? raw : manager() ? 'dashboard' : 'assets';

  if (!manager() && page !== 'assets') {
    location.hash = 'assets';

    return;
  }
  if (['users', 'audit-logs'].includes(page) && user().role !== 'Administrator') {
    location.hash = 'assets';

    return;
  }
  document.title = `${titles[page]} · AssetControl`;
  document.querySelector('#breadcrumb-current').textContent = titles[page];
  document.querySelectorAll('[data-route]').forEach((x) => {
    const active = x.dataset.route === page;

    x.classList.toggle('active', active);
    if (active) x.setAttribute('aria-current', 'page');
    else x.removeAttribute('aria-current');
  });
  content.replaceChildren(loading());

  try {
    const view =
      page === 'dashboard'
        ? await dashboardPage()
        : page === 'assets'
          ? await assetsPage(new URLSearchParams(search))
          : ['categories', 'departments', 'employees'].includes(page)
            ? await directoryPage(page)
            : page === 'users'
              ? await usersPage()
              : await operationsPage(page);

    if (generation !== routeGeneration || !user()) return;
    content.replaceChildren(
      view,
      h(
        'footer',
        { class: 'footer' },
        h('span', {}, 'AssetControl · Gestão que conecta.'),
        h('span', {}, 'Dados conectados à sua organização'),
      ),
    );
  } catch (e) {
    if (generation === routeGeneration && user())
      content.replaceChildren(
        h('div', { class: 'error', role: 'alert' }, e.message),
        button('Tentar novamente', 'arrow', route),
      );
  }
}

window.addEventListener('hashchange', route);
window.addEventListener('signed-in', () => {
  buildShell();
  if (!manager()) location.hash = 'assets';
  route();
});
window.addEventListener('signed-out', () => showLogin());
window.addEventListener('session-expired', () => {
  clearSession();
  showLogin('Sua sessão foi encerrada. Entre novamente para continuar.');
});
async function initialize() {
  app.replaceChildren(loading());

  try {
    if (await restoreSession()) {
      buildShell();
      await route();
    } else {
      showLogin();
    }
  } catch (error) {
    app.replaceChildren(
      h('div', { class: 'error', role: 'alert' }, error.message),
      button('Tentar novamente', 'arrow', initialize),
    );
  }
}

initialize();
