import { api, options, query } from '../api.js';
import { manager } from '../auth.js';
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
  badge,
  labels,
  assetCell,
  date,
  datetime,
  money,
  toast,
  loading,
} from '../ui.js';

export async function assetForm(asset, refresh) {
  try {
    const [categories, departments] = await Promise.all([
      options('categories'),
      options('departments'),
    ]);

    const available = (rows) => [
      { id: '', name: 'Selecione…' },
      ...rows.filter(
        (x) => x.isActive || x.id === asset?.categoryId || x.id === asset?.departmentId,
      ),
    ];

    if (!categories.some((x) => x.isActive) || !departments.some((x) => x.isActive)) {
      dialog(
        'Prepare seu inventário',
        h(
          'div',
          { class: 'hint' },
          'Antes de cadastrar um equipamento, cadastre pelo menos uma categoria e um departamento ativos nos menus laterais.',
        ),
      );

      return;
    }
    formDialog(
      asset ? 'Editar equipamento' : 'Novo equipamento',
      [
        inputField('name', 'Nome do equipamento', asset?.name, {
          maxlength: 160,
          full: true,
          placeholder: 'Ex.: Notebook Dell Latitude 5450',
        }),
        inputField('code', 'Código patrimonial', asset?.code, {
          maxlength: 60,
          placeholder: 'Ex.: PAT-0001',
        }),
        inputField('serialNumber', 'Número de série · opcional', asset?.serialNumber, {
          required: false,
          maxlength: 100,
        }),
        inputField('categoryId', 'Categoria', asset?.categoryId, {
          choices: available(categories),
        }),
        inputField('departmentId', 'Departamento', asset?.departmentId, {
          choices: available(departments),
          disabled: Boolean(asset),
          title: asset ? 'Use a ação Transferir para alterar o departamento.' : '',
        }),
        inputField('manufacturer', 'Fabricante', asset?.manufacturer, { maxlength: 100 }),
        inputField('model', 'Modelo', asset?.model, { maxlength: 100 }),
        inputField(
          'acquiredOn',
          'Data de aquisição',
          asset?.acquiredOn || new Date().toISOString().slice(0, 10),
          { type: 'date', max: new Date().toISOString().slice(0, 10) },
        ),
        inputField('acquisitionCost', 'Valor de aquisição (R$)', asset?.acquisitionCost ?? 0, {
          type: 'number',
          min: 0,
          max: 9999999999999999,
          step: '.01',
        }),
        inputField('description', 'Descrição · opcional', asset?.description, {
          type: 'textarea',
          required: false,
          full: true,
        }),
      ],
      async (data) => {
        await api(`assets${asset ? `/${asset.id}` : ''}`, {
          method: asset ? 'PUT' : 'POST',
          body: {
            ...data,
            acquisitionCost: Number(data.acquisitionCost),
            departmentId: asset?.departmentId || data.departmentId,
            version: asset?.version,
          },
        });

        toast(asset ? 'Equipamento atualizado.' : 'Equipamento cadastrado.');

        await refresh();
      },
      {
        submitText: asset ? 'Salvar alterações' : 'Cadastrar equipamento',
        hint: asset
          ? 'Para alterar o departamento, utilize a ação Transferir na ficha do equipamento.'
          : 'O equipamento será cadastrado como disponível. Patrimônio e número de série são únicos.',
      },
    );
  } catch (e) {
    toast(e.message, true);
  }
}

export async function maintenanceForm(asset, refresh) {
  const open = (target) =>
    formDialog(
      'Abrir manutenção',
      [
        inputField('asset', 'Equipamento', `${target.code} · ${target.name}`, {
          disabled: true,
          full: true,
        }),
        inputField('problem', 'Descrição do problema', '', { type: 'textarea', full: true }),
        inputField('type', 'Tipo de manutenção', 'Corrective', {
          choices: [
            { id: 'Corrective', name: 'Corretiva' },
            { id: 'Preventive', name: 'Preventiva' },
          ],
        }),
        inputField('technician', 'Técnico responsável', '', { maxlength: 160 }),
      ],
      async (data) => {
        await api('maintenances', {
          method: 'POST',
          body: { ...data, assetId: target.id, version: target.version },
        });

        toast('Manutenção aberta.');

        await refresh();
      },
      {
        submitText: 'Abrir manutenção',
        hint: 'Durante a manutenção, o equipamento fica indisponível para novas entregas. A associação atual é preservada.',
      },
    );

  if (asset) return open(asset);
  // Search is server-side; this selector can reach assets outside the first page.

  const results = h('div');
  const search = inputField('search', 'Busque por nome ou patrimônio', '', { required: false });
  const modal = dialog('Selecionar equipamento para manutenção', h('div', {}, search, results));
  let sequence = 0;

  async function find() {
    const generation = ++sequence;

    results.replaceChildren(loading());

    try {
      const page = await api(
        `assets?${query({ search: search.querySelector('input').value, pageSize: 20 })}`,
      );

      if (generation !== sequence || !modal.open) return;

      const rows = page.items.filter((x) => x.status !== 'Retired' && x.status !== 'InMaintenance');

      results.replaceChildren(
        rows.length
          ? h(
              'div',
              { style: 'margin-top:20px;display:grid;gap:8px' },
              rows.map((x) =>
                button(`${x.code} · ${x.name}`, 'monitor', () => {
                  modal.close();
                  open(x);
                }),
              ),
            )
          : empty('Nenhum equipamento elegível', 'Busque outro nome ou patrimônio.'),
      );
    } catch (e) {
      if (generation === sequence) results.replaceChildren(h('p', { class: 'error' }, e.message));
    }
  }

  let timer;

  search.addEventListener('input', () => {
    clearTimeout(timer);
    timer = setTimeout(find, 300);
  });

  await find();
}

async function operationForm(asset, operation, refresh) {
  try {
    let fields = [];

    if (operation === 'assignments')
      fields.push(
        inputField('employeeId', 'Colaborador responsável', '', {
          choices: [
            { id: '', name: 'Selecione…' },
            ...(await options('employees', { isActive: true })).map((x) => ({
              id: x.id,
              name: `${x.name} · ${x.registration}`,
            })),
          ],
          full: true,
        }),
      );
    if (operation === 'transfers')
      fields.push(
        inputField('departmentId', 'Departamento de destino', '', {
          choices: [
            { id: '', name: 'Selecione…' },
            ...(await options('departments', { isActive: true })).filter(
              (x) => x.id !== asset.departmentId,
            ),
          ],
          full: true,
        }),
      );
    fields.push(
      inputField(
        'notes',
        operation === 'retire' ? 'Motivo da baixa' : 'Observações · opcional',
        '',
        { type: 'textarea', required: operation === 'retire', full: true },
      ),
    );

    const titles = {
      assignments: 'Entregar equipamento',
      returns: 'Registrar devolução',
      transfers: 'Transferir equipamento',
      retire: 'Confirmar baixa patrimonial',
    };

    formDialog(
      titles[operation],
      fields,
      async (data) => {
        await api(`assets/${asset.id}/${operation}`, {
          method: 'POST',
          body: { ...data, version: asset.version },
        });

        toast('Operação registrada com sucesso.');

        await refresh();
      },
      {
        submitText: operation === 'retire' ? 'Confirmar baixa' : 'Confirmar operação',
        hint:
          operation === 'retire'
            ? `A baixa de ${asset.code} é permanente. O histórico será preservado.`
            : `${asset.code} · ${asset.name}. Esta operação será registrada no histórico e na auditoria.`,
      },
    );
  } catch (e) {
    toast(e.message, true);
  }
}

export async function assetDetails(id, refresh) {
  try {
    const asset = await api(`assets/${id}`);

    const data = [
      ['Patrimônio', asset.code],
      ['Situação', badge(asset.status)],
      ['Categoria', asset.category],
      ['Departamento', asset.department],
      ['Fabricante / modelo', `${asset.manufacturer} · ${asset.model}`],
      ['Número de série', asset.serialNumber || 'Não informado'],
      ['Aquisição', date(asset.acquiredOn)],
      ['Valor de aquisição', money(asset.acquisitionCost)],
      ['Responsável atual', asset.employee || 'Sem associação'],
      ['Descrição', asset.description || '—'],
    ];
    const content = h(
      'div',
      {},
      h(
        'dl',
        { class: 'details-grid' },
        data.map(([key, value]) => h('div', {}, h('dt', {}, key), h('dd', {}, value))),
      ),
    );
    const modal = dialog(asset.name, content);
    const update = async () => {
      modal.close();

      await refresh();
    };

    if (manager() && asset.status !== 'Retired') {
      content.append(
        h(
          'div',
          { class: 'detail-actions' },
          button('Editar', 'edit', () => assetForm(asset, update)),
          asset.status === 'Available' &&
            button('Entregar', 'people', () => operationForm(asset, 'assignments', update)),
          asset.employeeId &&
            button('Devolver', 'transfer', () => operationForm(asset, 'returns', update)),
          button('Transferir', 'building', () => operationForm(asset, 'transfers', update)),
          asset.status !== 'InMaintenance' &&
            button('Manutenção', 'tool', () => maintenanceForm(asset, update)),
          asset.status === 'Available' &&
            button('Dar baixa', 'archive', () => operationForm(asset, 'retire', update), 'danger'),
        ),
      );
    }

    const history = h(
      'div',
      { class: 'history' },
      h('h3', {}, 'Histórico de movimentações'),
      loading(),
    );

    content.append(history);

    let page = 1;

    async function loadHistory() {
      const result = await api(`assets/${id}/movements?${query({ page, pageSize: 5 })}`);

      history.replaceChildren(
        h('h3', {}, 'Histórico de movimentações'),
        result.total
          ? h(
              'div',
              {},
              result.items.map((x) =>
                h(
                  'div',
                  { class: 'timeline-row' },
                  h('span', { class: 'timeline-dot' }, icon('transfer')),
                  h(
                    'div',
                    {},
                    h('strong', {}, labels[x.type], x.employee ? ` · ${x.employee}` : ''),
                    h('p', {}, `${x.toDepartment} · ${x.actor}`),
                    x.notes && h('p', {}, x.notes),
                    h('small', { class: 'muted' }, datetime(x.createdAt)),
                  ),
                ),
              ),
            )
          : empty(
              'Histórico ainda vazio',
              'As próximas movimentações serão registradas aqui.',
              'clock',
            ),
        result.total > 5 &&
          pagination(result, async (value) => {
            page = value;

            try {
              await loadHistory();
            } catch (e) {
              toast(e.message, true);
            }
          }),
      );
    }

    await loadHistory();
  } catch (e) {
    toast(e.message, true);
  }
}

export async function assetsPage(params = new URLSearchParams()) {
  const root = h('div');
  const results = h('div');
  let page = 1;
  const [categories, departments] = manager()
    ? await Promise.all([options('categories'), options('departments')])
    : [[], []];
  const search = inputField('search', 'Pesquisa', params.get('search') || '', {
    required: false,
    placeholder: 'Nome, patrimônio ou número de série',
  });
  const category = inputField('categoryId', 'Categoria', '', {
    required: false,
    choices: [{ id: '', name: 'Todas as categorias' }, ...categories],
  });
  const department = inputField('departmentId', 'Departamento', '', {
    required: false,
    choices: [{ id: '', name: 'Todos os departamentos' }, ...departments],
  });
  const status = inputField('status', 'Situação', '', {
    required: false,
    choices: [
      { id: '', name: 'Todas as situações' },
      ...['Available', 'InUse', 'InMaintenance', 'Retired'].map((x) => ({
        id: x,
        name: labels[x],
      })),
    ],
  });
  const filter = h(
    'form',
    { class: 'toolbar' },
    search,
    manager() && category,
    manager() && department,
    status,
    h('button', { type: 'submit', class: 'btn primary' }, icon('filter'), 'Filtrar'),
  );

  filter.addEventListener('submit', (event) => {
    event.preventDefault();
    page = 1;
    load();
  });

  const load = async () => {
    results.replaceChildren(loading());

    try {
      const values = Object.fromEntries(new FormData(filter));

      const result = await api(`assets?${query({ ...values, page })}`);

      results.replaceChildren(
        h(
          'section',
          { class: 'panel' },
          h(
            'div',
            { class: 'panel-head' },
            h('h2', {}, 'Inventário de equipamentos'),
            h(
              'span',
              { class: 'muted', style: 'font-size:11px' },
              `${result.total} equipamento(s)`,
            ),
          ),
          result.items.length
            ? table(
                [
                  'Equipamento',
                  'Patrimônio',
                  'Categoria',
                  'Departamento',
                  'Situação',
                  'Responsável',
                  '',
                ],
                result.items.map((a) => [
                  assetCell(a, () => assetDetails(a.id, load)),
                  h('span', { class: 'mono' }, a.code),
                  a.category,
                  a.department,
                  badge(a.status),
                  a.employee || h('span', { class: 'muted' }, 'Não associado'),
                  iconButton('eye', `Ver ${a.name}`, () => assetDetails(a.id, load)),
                ]),
              )
            : empty(
                'Nenhum equipamento encontrado',
                manager()
                  ? 'Cadastre seu primeiro equipamento ou ajuste os filtros da pesquisa.'
                  : 'Você ainda não possui equipamentos associados à sua identidade.',
                'monitor',
              ),
          pagination(result, (value) => {
            page = value;
            load();
          }),
        ),
      );
    } catch (e) {
      results.replaceChildren(h('div', { class: 'error', role: 'alert' }, e.message));
    }
  };

  root.append(
    heading(
      manager() ? 'Equipamentos' : 'Meus equipamentos',
      'Visibilidade e controle em cada etapa do ciclo de vida.',
      manager() ? [button('Novo equipamento', 'plus', () => assetForm(null, load), 'primary')] : [],
    ),
    filter,
    results,
  );

  await load();

  if (params.has('new') && manager()) await assetForm(null, load);

  return root;
}
