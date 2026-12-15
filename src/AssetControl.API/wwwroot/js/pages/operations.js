import { api, query } from '../api.js';
import { maintenanceForm } from './assets.js';
import {
  h,
  icon,
  button,
  heading,
  table,
  empty,
  pagination,
  inputField,
  formDialog,
  badge,
  assetCell,
  datetime,
  money,
  labels,
  toast,
  loading,
} from '../ui.js';

export async function operationsPage(resource) {
  const maintenance = resource === 'maintenances',
    audit = resource === 'audit-logs';
  const title = maintenance ? 'Manutenções' : audit ? 'Auditoria' : 'Movimentações';
  const subtitle = maintenance
    ? 'Cuide dos equipamentos que fazem a sua empresa funcionar.'
    : audit
      ? 'Rastreabilidade das operações e dos acessos à plataforma.'
      : 'A história de cada entrega, devolução e transferência.';
  let page = 1;
  const results = h('div');
  const search = inputField('search', 'Pesquisa', '', {
    required: false,
    placeholder: audit ? 'Entidade, operação ou identificador' : 'Buscar equipamento ou patrimônio',
  });
  const openOnly = inputField('openOnly', 'Exibir', 'false', {
    required: false,
    choices: [
      { id: 'false', name: 'Todas as manutenções' },
      { id: 'true', name: 'Somente em aberto' },
    ],
  });
  const filters = h(
    'form',
    { class: 'toolbar' },
    search,
    maintenance && openOnly,
    h('button', { class: 'btn primary', type: 'submit' }, icon('filter'), 'Filtrar'),
  );

  filters.addEventListener('submit', (event) => {
    event.preventDefault();
    page = 1;
    load();
  });
  function finish(record, cancel) {
    formDialog(
      cancel ? 'Cancelar manutenção' : 'Concluir manutenção',
      [
        inputField('cost', 'Custo total (R$)', 0, {
          type: 'number',
          min: 0,
          max: 9999999999999999,
          step: '.01',
        }),
        inputField(
          'finishedAt',
          'Data e hora da conclusão',
          new Date(Date.now() - new Date().getTimezoneOffset() * 60000).toISOString().slice(0, 16),
          { type: 'datetime-local' },
        ),
        inputField('notes', 'Observações · opcional', '', {
          type: 'textarea',
          required: false,
          full: true,
        }),
      ],
      async (data) => {
        await api(`maintenances/${record.id}/${cancel ? 'cancel' : 'complete'}`, {
          method: 'POST',
          body: {
            ...data,
            cost: Number(data.cost),
            finishedAt: new Date(data.finishedAt).toISOString(),
            version: record.assetVersion,
          },
        });

        toast(cancel ? 'Manutenção cancelada.' : 'Manutenção concluída.');

        await load();
      },
      {
        submitText: cancel ? 'Confirmar cancelamento' : 'Concluir manutenção',
        hint: `${record.assetCode} · ${record.asset}. O status do equipamento será restaurado de acordo com a associação atual.`,
      },
    );
  }
  async function load() {
    results.replaceChildren(loading());

    try {
      const result = await api(
        `${resource}?${query({ ...Object.fromEntries(new FormData(filters)), page })}`,
      );

      let headers, rows;

      if (maintenance) {
        headers = [
          'Equipamento',
          'Problema / técnico',
          'Tipo',
          'Situação',
          'Abertura',
          'Custo',
          'Ações',
        ];
        rows = result.items.map((x) => [
          assetCell(x),
          h(
            'div',
            {},
            h(
              'strong',
              { class: 'cell-title', style: 'white-space:normal;max-width:240px;line-height:1.6' },
              x.problem,
            ),
            h('span', { class: 'cell-sub' }, x.technician),
            x.notes && h('span', { class: 'cell-sub' }, x.notes),
          ),
          labels[x.type],
          badge(x.status),
          h(
            'div',
            { class: 'mono' },
            datetime(x.createdAt),
            x.finishedAt && h('span', { class: 'cell-sub' }, `Fim: ${datetime(x.finishedAt)}`),
          ),
          money(x.cost),
          x.status === 'Open'
            ? h(
                'div',
                { style: 'display:flex;gap:7px' },
                button('Concluir', 'check', () => finish(x, false)),
                button('Cancelar', null, () => finish(x, true)),
              )
            : '—',
        ]);
      } else if (audit) {
        headers = ['Data e hora', 'Usuário', 'Operação', 'Entidade', 'Identificador'];
        rows = result.items.map((x) => [
          h('span', { class: 'mono' }, datetime(x.createdAt)),
          x.actor,
          labels[x.operation] || x.operation,
          labels[x.entity] || x.entity,
          h('span', { class: 'mono' }, x.recordId),
        ]);
      } else {
        headers = [
          'Equipamento',
          'Movimentação',
          'Colaborador',
          'Departamento',
          'Operador',
          'Data / observações',
        ];
        rows = result.items.map((x) => [
          assetCell(x),
          h('span', { class: 'badge InUse' }, labels[x.type]),
          x.employee || '—',
          x.fromDepartment ? `${x.fromDepartment} → ${x.toDepartment}` : x.toDepartment,
          x.actor,
          h(
            'div',
            {},
            h('span', { class: 'mono' }, datetime(x.createdAt)),
            x.notes &&
              h(
                'span',
                { class: 'cell-sub', style: 'white-space:normal;max-width:240px' },
                x.notes,
              ),
          ),
        ]);
      }
      results.replaceChildren(
        h(
          'section',
          { class: 'panel' },
          h(
            'div',
            { class: 'panel-head' },
            h(
              'h2',
              {},
              audit
                ? 'Registro de atividades'
                : maintenance
                  ? 'Histórico de manutenções'
                  : 'Histórico de movimentações',
            ),
            h('span', { class: 'muted', style: 'font-size:11px' }, `${result.total} registro(s)`),
          ),
          result.items.length
            ? table(headers, rows)
            : empty(
                'Nenhum registro encontrado',
                maintenance
                  ? 'Abra uma manutenção para acompanhar o atendimento de um equipamento.'
                  : 'As atividades registradas aparecerão aqui.',
                maintenance ? 'tool' : audit ? 'shield' : 'transfer',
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
    heading(
      title,
      subtitle,
      maintenance
        ? [
            button(
              'Abrir manutenção',
              'plus',
              () => maintenanceForm(null, load).catch((e) => toast(e.message, true)),
              'primary',
            ),
          ]
        : [h('span', { class: 'chip' }, 'Histórico preservado')],
    ),
    filters,
    results,
  );

  await load();

  return root;
}
