import { api, query, options } from '../api.js';
import {
  h,
  icon,
  button,
  iconButton,
  heading,
  table,
  empty,
  pagination,
  inputField,
  formDialog,
  dialog,
  activeBadge,
  assetCell,
  badge,
  toast,
  loading,
} from '../ui.js';

const configuration = {
  categories: {
    title: 'Categorias',
    singular: 'categoria',
    subtitle: 'Organize seu inventário por tipo de equipamento.',
    name: 'tag',
  },
  departments: {
    title: 'Departamentos',
    singular: 'departamento',
    subtitle: 'Conecte seus ativos à estrutura da organização.',
    name: 'building',
  },
  employees: {
    title: 'Colaboradores',
    singular: 'colaborador',
    subtitle: 'Pessoas e equipamentos, com responsabilidades claras.',
    name: 'people',
  },
};

export async function directoryPage(resource) {
  const config = configuration[resource],
    isEmployee = resource === 'employees';
  const results = h('div');
  let page = 1;
  const search = inputField('search', 'Pesquisa', '', {
    required: false,
    placeholder: isEmployee ? 'Nome, e-mail ou matrícula' : `Buscar ${config.singular}`,
  });
  const active = inputField('isActive', 'Situação', '', {
    required: false,
    choices: [
      { id: '', name: 'Todos os registros' },
      { id: 'true', name: 'Ativos' },
      { id: 'false', name: 'Inativos' },
    ],
  });
  const filters = h(
    'form',
    { class: 'toolbar' },
    search,
    active,
    h('button', { class: 'btn primary', type: 'submit' }, icon('filter'), 'Filtrar'),
  );

  filters.addEventListener('submit', (event) => {
    event.preventDefault();
    page = 1;
    load();
  });
  async function edit(record) {
    try {
      const departments = isEmployee ? await options('departments') : [];
      const fields = [
        inputField('name', 'Nome', record?.name, { maxlength: 160, full: !isEmployee }),
      ];

      if (isEmployee)
        fields.push(
          inputField('email', 'E-mail corporativo', record?.email, {
            type: 'email',
            maxlength: 254,
          }),
          inputField('registration', 'Matrícula', record?.registration, { maxlength: 50 }),
          inputField('jobTitle', 'Cargo', record?.jobTitle, { maxlength: 160 }),
          inputField('departmentId', 'Departamento', record?.departmentId, {
            full: true,
            choices: [
              { id: '', name: 'Selecione…' },
              ...departments.filter((x) => x.isActive || x.id === record?.departmentId),
            ],
          }),
        );
      else
        fields.push(
          inputField('description', 'Descrição · opcional', record?.description, {
            type: 'textarea',
            required: false,
            full: true,
          }),
        );
      fields.push(
        inputField('isActive', 'Registro ativo', record?.isActive ?? true, { type: 'checkbox' }),
      );
      formDialog(
        `${record ? 'Editar' : 'Cadastrar'} ${config.singular}`,
        fields,
        async (data) => {
          await api(`${resource}${record ? `/${record.id}` : ''}`, {
            method: record ? 'PUT' : 'POST',
            body: { ...data, version: record?.version },
          });

          toast('Registro salvo com sucesso.');

          await load();
        },
        {
          submitText: record ? 'Salvar alterações' : 'Cadastrar',
          hint: 'A desativação preserva todos os relacionamentos e o histórico. Registros inativos não podem receber novas associações.',
        },
      );
    } catch (e) {
      toast(e.message, true);
    }
  }
  async function equipment(record) {
    const body = h('div', {}, loading());
    const modal = dialog(`Equipamentos · ${record.name}`, body);
    let assetPage = 1;

    async function get() {
      try {
        const result = await api(
          `assets?${query({ [isEmployee ? 'employeeId' : 'departmentId']: record.id, page: assetPage, pageSize: 5 })}`,
        );

        if (!modal.open) return;
        body.replaceChildren(
          result.total
            ? table(
                ['Equipamento', 'Patrimônio', 'Situação'],
                result.items.map((x) => [assetCell(x), x.code, badge(x.status)]),
              )
            : empty(
                'Nenhum equipamento associado',
                'Os equipamentos associados aparecerão aqui.',
                'monitor',
              ),
          pagination(result, (n) => {
            assetPage = n;
            get();
          }),
        );
      } catch (e) {
        body.replaceChildren(h('p', { class: 'error' }, e.message));
      }
    }

    await get();
  }
  async function load() {
    results.replaceChildren(loading());

    try {
      const result = await api(
        `${resource}?${query({ ...Object.fromEntries(new FormData(filters)), page })}`,
      );

      results.replaceChildren(
        h(
          'section',
          { class: 'panel' },
          h(
            'div',
            { class: 'panel-head' },
            h('h2', {}, config.title),
            h('span', { class: 'muted', style: 'font-size:11px' }, `${result.total} registro(s)`),
          ),
          result.items.length
            ? table(
                isEmployee
                  ? ['Colaborador', 'Matrícula', 'Departamento', 'Cargo', 'Situação', 'Ações']
                  : ['Nome', 'Descrição', 'Situação', 'Ações'],
                result.items.map((x) => {
                  const actions = h(
                    'div',
                    {},
                    resource !== 'categories' &&
                      iconButton('monitor', 'Consultar equipamentos', () => equipment(x)),
                    iconButton('edit', `Editar ${x.name}`, () => edit(x)),
                  );

                  return isEmployee
                    ? [
                        h(
                          'div',
                          {},
                          h('strong', { class: 'cell-title' }, x.name),
                          h('span', { class: 'cell-sub' }, x.email),
                        ),
                        h('span', { class: 'mono' }, x.registration),
                        x.department,
                        x.jobTitle,
                        activeBadge(x.isActive),
                        actions,
                      ]
                    : [
                        h(
                          'div',
                          { class: 'asset-cell' },
                          h('span', { class: 'device-thumb' }, icon(config.name)),
                          h('strong', { class: 'cell-title' }, x.name),
                        ),
                        x.description || '—',
                        activeBadge(x.isActive),
                        actions,
                      ];
                }),
              )
            : empty(
                `Nenhum ${config.singular} encontrado`,
                'Cadastre um registro ou ajuste os filtros.',
                config.name,
              ),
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
    heading(config.title, config.subtitle, [
      button(`Cadastrar ${config.singular}`, 'plus', () => edit(), 'primary'),
    ]),
    filters,
    results,
  );

  await load();

  return root;
}
