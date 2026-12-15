const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { test } = require('node:test');

async function frontend({ authenticated = true, failNetwork = false } = {}) {
  const requests = [];
  const events = new EventTarget();
  const timers = new Map();
  let timerId = 0;
  const session = {
    user: { id: 'test-user', name: 'Pessoa', role: 'Administrator' },
    expiresAt: new Date(Date.now() + 900000).toISOString(),
  };
  const context = vm.createContext({
    Event,
    window: events,
    AbortSignal,
    URLSearchParams,
    setTimeout(callback, delay) {
      timers.set(++timerId, { callback, delay });
      return timerId;
    },
    clearTimeout(id) {
      timers.delete(id);
    },
    async fetch(url, options) {
      if (failNetwork) throw new TypeError('Offline');

      requests.push({ url, ...options });
      if (url === '/api/auth/csrf') return Response.json({ requestToken: 'csrf-request-token' });
      if (url === '/api/auth/me')
        return authenticated ? Response.json(session) : Response.json({}, { status: 401 });
      if (url === '/api/auth/logout') {
        authenticated = false;
        return new Response(null, { status: 204 });
      }
      return authenticated ? Response.json({}) : Response.json({}, { status: 401 });
    },
  });
  const root = path.resolve(__dirname, '../src/AssetControl.API/wwwroot/js');
  const modules = new Map();
  const ui = new vm.SyntheticModule(['h', 'icon', 'inputField', 'labels', 'toast'], function () {
    for (const name of ['h', 'icon', 'inputField', 'toast']) this.setExport(name, () => {});
    this.setExport('labels', {});
  }, { context });

  async function load(name) {
    if (name === './ui.js') return ui;
    if (modules.has(name)) return modules.get(name);

    const module = new vm.SourceTextModule(fs.readFileSync(path.join(root, name), 'utf8'), { context });
    modules.set(name, module);
    await module.link(load);
    return module;
  }

  const auth = await load('./auth.js');
  await auth.evaluate();

  return { auth: auth.namespace, api: modules.get('./api.js').namespace, requests, events, timers, session };
}

test('fresh page memory restores user and expiry from /me using the cookie transport', async () => {
  for (let reload = 0; reload < 2; reload++) {
    const page = await frontend();

    assert.equal(page.auth.user(), null);
    assert.equal(await page.auth.restoreSession(), true);
    assert.equal(page.auth.user().id, page.session.user.id);
    assert.equal(page.requests[0].url, '/api/auth/me');
    assert.equal(page.requests[0].credentials, 'same-origin');
    assert.equal(page.requests[0].headers.Authorization, undefined);
    assert.equal(page.timers.size, 1);
    assert.ok([...page.timers.values()][0].delay > 0);
  }
});

test('mutations send CSRF, reuse it until reset, and never send a bearer header', async () => {
  const page = await frontend();

  await page.api.api('assets', { method: 'POST', body: {} });
  await page.api.api('assets/test', { method: 'PUT', body: {} });
  assert.equal(page.requests.filter(request => request.url === '/api/auth/csrf').length, 1);
  for (const request of page.requests.filter(request => request.method !== 'GET')) {
    assert.equal(request.headers['X-CSRF-TOKEN'], 'csrf-request-token');
    assert.equal(request.headers.Authorization, undefined);
  }

  page.api.resetCsrfToken();
  await page.api.api('assets', { method: 'POST', body: {} });
  assert.equal(page.requests.filter(request => request.url === '/api/auth/csrf').length, 2);
});

test('logout clears client state after the protected server request and /me rejects the next reload', async () => {
  const page = await frontend();
  let signedOut = 0;
  page.events.addEventListener('signed-out', () => signedOut++);
  await page.auth.restoreSession();

  await page.auth.logout();

  assert.equal(page.auth.user(), null);
  assert.equal(page.timers.size, 0);
  assert.equal(signedOut, 1);
  assert.equal(await page.auth.restoreSession(), false);
  assert.equal(page.requests.find(request => request.url === '/api/auth/logout').headers['X-CSRF-TOKEN'], 'csrf-request-token');
});

test('expiry timer and unauthorized navigation signal session expiration', async () => {
  const page = await frontend();
  let expired = 0;
  page.events.addEventListener('session-expired', () => expired++);
  await page.auth.restoreSession();

  [...page.timers.values()][0].callback();
  assert.equal(expired, 1);

  const anonymous = await frontend({ authenticated: false });
  anonymous.events.addEventListener('session-expired', () => expired++);
  assert.equal(await anonymous.auth.restoreSession(), false);
  await assert.rejects(anonymous.api.api('assets'), error => error.status === 401);
  assert.equal(expired, 2);
});

test('a network failure during restoration stays an error instead of silently assuming logout', async () => {
  const page = await frontend({ failNetwork: true });

  await assert.rejects(page.auth.restoreSession(), /Não foi possível conectar/);
});
