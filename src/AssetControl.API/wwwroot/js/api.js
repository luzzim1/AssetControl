// Only the CSRF request token is available to JavaScript. The JWT stays in an HttpOnly cookie.
let csrfRequest = null;

export const resetCsrfToken = () => {
  csrfRequest = null;
};

async function csrfToken() {
  csrfRequest ??= api('auth/csrf');

  try {
    return (await csrfRequest).requestToken;
  } catch (error) {
    resetCsrfToken();
    throw error;
  }
}

export async function api(path, { method = 'GET', body, signal } = {}) {
  const headers = { Accept: 'application/json' };

  if (!['GET', 'HEAD', 'OPTIONS'].includes(method.toUpperCase()))
    headers['X-CSRF-TOKEN'] = await csrfToken();
  if (body !== undefined) headers['Content-Type'] = 'application/json';

  let response;

  try {
    response = await fetch(`/api/${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      credentials: 'same-origin',
      signal: signal || AbortSignal.timeout(20000),
      cache: 'no-store',
    });
  } catch (error) {
    if (error.name === 'AbortError') throw error;
    throw new Error(
      'Não foi possível conectar ao servidor. Verifique sua conexão e tente novamente.',
    );
  }

  if (!response.ok) {
    if (response.status === 401 && !['auth/login', 'auth/me'].includes(path)) {
      resetCsrfToken();
      window.dispatchEvent(new Event('session-expired'));
    }

    const problem = await response.json().catch(() => null);

    const validation = problem?.errors ? Object.values(problem.errors).flat().join(' ') : '';
    const message =
      response.status === 401
        ? 'E-mail ou senha inválidos, ou sessão encerrada.'
        : response.status === 403
          ? 'Você não tem permissão para acessar este recurso.'
          : validation ||
            problem?.title ||
            `Não foi possível concluir a operação (${response.status}).`;

    const error = new Error(message);
    error.status = response.status;

    throw error;
  }

  return response.status === 204 ? null : response.json();
}

export function query(values = {}) {
  return new URLSearchParams(
    Object.entries(values).filter(([, v]) => v !== '' && v !== null && v !== undefined),
  ).toString();
}

// Load every page for selection controls, instead of silently truncating them at 100 records.
export async function options(resource, extra = {}) {
  const items = [];
  let page = 1,
    result;

  do {
    result = await api(`${resource}?${query({ ...extra, page, pageSize: 100 })}`);
    items.push(...result.items);
    page++;
  } while (result.items.length && items.length < result.total);

  return items;
}
