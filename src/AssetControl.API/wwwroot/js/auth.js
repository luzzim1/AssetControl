import { api, resetCsrfToken } from './api.js';
import { h, icon, inputField, labels, toast } from './ui.js';

let current = null,
  expiryTimer;

export const user = () => current;

export const manager = () => current?.role === 'Administrator' || current?.role === 'Technician';

export function clearSession() {
  current = null;
  resetCsrfToken();
  clearTimeout(expiryTimer);
}

export async function restoreSession() {
  try {
    const session = await api('auth/me');

    current = session.user;
    clearTimeout(expiryTimer);
    expiryTimer = setTimeout(
      () => window.dispatchEvent(new Event('session-expired')),
      Math.max(0, new Date(session.expiresAt).getTime() - Date.now()),
    );

    return true;
  } catch (error) {
    if (error.status !== 401) throw error;

    clearSession();
    return false;
  }
}

export async function logout() {
  await api('auth/logout', { method: 'POST' });

  clearSession();
  window.dispatchEvent(new Event('signed-out'));
}

export function brand() {
  return h(
    'a',
    { class: 'brand', href: '#dashboard', 'aria-label': 'AssetControl, início' },
    h('img', { src: '/assets/mark.svg', alt: '' }),
    h('span', {}, 'Asset', h('span', {}, 'Control')),
  );
}

export function loginPage(message) {
  const error = h('div', { class: 'error', role: 'alert', hidden: !message }, message || '');
  const submit = h(
    'button',
    { class: 'btn primary', type: 'submit' },
    h('span', {}, 'Entrar na plataforma'),
    icon('arrow'),
  );
  const form = h(
    'form',
    { class: 'login-form' },
    h('div', { class: 'eyebrow' }, 'Bem-vindo ao AssetControl'),
    h('h2', {}, 'Tudo sob controle.'),
    h('p', {}, 'Acesse sua conta para acompanhar os ativos de TI da sua organização.'),
    error,
    inputField('email', 'E-mail corporativo', '', {
      type: 'email',
      placeholder: 'voce@empresa.com.br',
      autocomplete: 'username',
      maxlength: 254,
    }),
    inputField('password', 'Senha', '', {
      type: 'password',
      placeholder: 'Digite sua senha',
      autocomplete: 'current-password',
      maxlength: 128,
    }),
    submit,
    h(
      'div',
      { class: 'login-secure' },
      icon('lock'),
      'Acesso seguro · Uso exclusivo de pessoas autorizadas',
    ),
    h(
      'div',
      { class: 'login-support' },
      'Ainda não tem acesso?',
      h('br'),
      h('strong', {}, 'Solicite uma conta ao administrador de TI.'),
    ),
  );

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    submit.disabled = true;
    error.hidden = true;

    try {
      await api('auth/login', {
        method: 'POST',
        body: Object.fromEntries(new FormData(form)),
      });

      resetCsrfToken();
      if (!(await restoreSession())) throw new Error('Não foi possível confirmar sua sessão. Entre novamente.');

      window.dispatchEvent(new Event('signed-in'));
    } catch (e) {
      error.textContent = e.message;
      error.hidden = false;
    } finally {
      submit.disabled = false;
    }
  });

  return h(
    'div',
    { class: 'login-layout' },
    h(
      'section',
      { class: 'login-brand-panel' },
      brand(),
      h(
        'div',
        { class: 'login-story' },
        h('div', { class: 'eyebrow' }, 'Gestão inteligente de ativos de TI'),
        h(
          'h1',
          {},
          'Cada ativo.',
          h('br'),
          'Uma história.',
          h('br'),
          h('em', {}, 'Todo o controle.'),
        ),
        h(
          'p',
          {},
          'Conecte equipamentos, pessoas e processos em um só lugar. Mais visibilidade para a sua TI, do início ao fim.',
        ),
        h(
          'div',
          { class: 'abstract-devices', 'aria-hidden': 'true' },
          h('div', { class: 'device-monitor' }),
          h('div', { class: 'device-phone' }),
          h('div', { class: 'device-status' }, 'Patrimônio conectado'),
        ),
        h(
          'div',
          { class: 'login-feature' },
          icon('shield'),
          'Rastreabilidade em cada movimentação',
        ),
      ),
      h(
        'div',
        { class: 'login-panel-footer' },
        h('span', {}, 'AssetControl · Gestão que conecta.'),
        h('span', {}, 'Feito para a sua TI'),
      ),
    ),
    h('section', { class: 'login-form-panel' }, form),
  );
}
