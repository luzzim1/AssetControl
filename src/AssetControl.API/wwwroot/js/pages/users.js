import { api, options, query } from '../api.js';
import { user } from '../auth.js';
import {
  h,
  icon,
  button,
  iconButton,
  heading,
  inputField,
  formDialog,
  table,
  pagination,
  empty,
  activeBadge,
  labels,
  toast,
  loading,
} from '../ui.js';

export async function usersPage() {
  let page = 1;
  const results = h('div');
  const filters = h(
    'form',
    { class: 'toolbar' },
    inputField('search', 'Pesquisa', '', {
      required: false,
      placeholder: 'Buscar por nome ou e-mail',
    }),
    h('button', { class: 'btn primary', type: 'submit' }, icon('filter'), 'Filtrar'),
  );

  filters.addEventListener('submit', (event) => {
    event.preventDefault();
    page = 1;
    load();
  });
  async function edit(record) {
    try {
      const employees = await options('employees');

      const fields = [
        inputField('name', 'Nome', record?.name, { maxlength: 160 }),
        inputField('email', 'E-mail de acesso', record?.email, {
          type: 'email',
          disabled: Boolean(record),
          maxlength: 254,
        }),
        inputField('role', 'Perfil de acesso', record?.role || 'Technician', {
          choices: ['Administrator', 'Technician', 'Employee'].map((x) => ({
            id: x,
            name: labels[x],
          })),
        }),
        inputField('employeeId', 'Vínculo com colaborador', record?.employeeId || '', {
          required: false,
          choices: [
            { id: '', name: 'Sem vínculo' },
            ...employees.filter((x) => x.isActive || x.id === record?.employeeId),
          ],
        }),
      ];

      if (record)
        fields.push(inputField('isActive', 'Usuário ativo', record.isActive, { type: 'checkbox' }));
      else
        fields.push(
          inputField('password', 'Senha inicial', '', {
            type: 'password',
            minlength: 12,
            maxlength: 128,
            autocomplete: 'new-password',
            full: true,
          }),
        );
      formDialog(
        record ? 'Editar acesso do usuário' : 'Novo usuário',
        fields,
        async (data) => {
          await api(`users${record ? `/${record.id}` : ''}`, {
            method: record ? 'PUT' : 'POST',
            body: { ...data, employeeId: data.employeeId || null, version: record?.version },
          });

          toast('Usuário salvo com sucesso.');

          await load();
        },
        {
          submitText: record ? 'Salvar acesso' : 'Cadastrar usuário',
          hint: 'Colaboradores precisam de vínculo para consultar seus equipamentos. Senhas exigem 12 caracteres, maiúscula, minúscula, número e símbolo. Alterar o acesso encerra as sessões existentes.',
        },
      );
    } catch (e) {
      toast(e.message, true);
    }
  }
  async function load() {
    results.replaceChildren(loading());

    try {
      const result = await api(
        `users?${query({ ...Object.fromEntries(new FormData(filters)), page })}`,
      );

      results.replaceChildren(
        h(
          'section',
          { class: 'panel' },
          h(
            'div',
            { class: 'panel-head' },
            h('h2', {}, 'Acesso à plataforma'),
            h('span', { class: 'muted', style: 'font-size:11px' }, `${result.total} usuário(s)`),
          ),
          result.items.length
            ? table(
                ['Usuário', 'E-mail', 'Perfil', 'Situação', ''],
                result.items.map((x) => [
                  h(
                    'div',
                    { class: 'asset-cell' },
                    h('span', { class: 'avatar' }, x.name.slice(0, 2).toUpperCase()),
                    h('strong', { class: 'cell-title' }, x.name),
                  ),
                  x.email,
                  labels[x.role],
                  activeBadge(x.isActive),
                  x.id !== user().id
                    ? iconButton('edit', `Editar acesso de ${x.name}`, () => edit(x))
                    : h('span', { class: 'muted' }, 'Você'),
                ]),
              )
            : empty(),
          pagination(result, (n) => {
            page = n;
            load();
          }),
        ),
      );
    } catch (e) {
      results.replaceChildren(h('p', { class: 'error' }, e.message));
    }
  }

  const root = h(
    'div',
    {},
    heading('Usuários', 'A pessoa certa, com o nível de acesso adequado.', [
      button('Novo usuário', 'plus', () => edit(), 'primary'),
    ]),
    filters,
    results,
  );

  await load();

  return root;
}
