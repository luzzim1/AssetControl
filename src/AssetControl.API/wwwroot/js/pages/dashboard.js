import { api } from '../api.js';
import {
  h,
  icon,
  heading,
  panel,
  empty,
  linkAction,
  table,
  assetCell,
  badge,
  datetime,
  money,
  labels,
} from '../ui.js';
import { user } from '../auth.js';
export async function dashboardPage() {
  const d = await api('dashboard');
  const stat = (title, value, name, foot, primary = false) =>
    h(
      'article',
      { class: `stat-card ${primary ? 'primary' : ''}` },
      h('div', { class: 'stat-top' }, title, h('span', { class: 'stat-icon' }, icon(name))),
      h('div', { class: 'stat-value' }, value.toLocaleString('pt-BR')),
      h('div', { class: 'stat-foot' }, h('span', { class: 'stat-dot' }), foot),
    );
  const colors = ['#4168df', '#9bafee', '#5ab79a', '#e9bd70', '#bbc5d7'];
  const shown = [...d.categories.slice(0, 4)];
  if (d.categories.length > 4)
    shown.push({
      name: 'Outras categorias',
      count: d.categories.slice(4).reduce((n, x) => n + x.count, 0),
    });
  let position = 0;
  const stops = shown.map((x, i) => {
    const start = position;
    position += (x.count / (d.total || 1)) * 100;
    return `${colors[i]} ${start}% ${position}%`;
  });
  const distribution = d.total
    ? h(
        'div',
        { class: 'distribution-body' },
        h(
          'div',
          {
            class: 'donut',
            style: `background:conic-gradient(${stops.join(',')})`,
            role: 'img',
            'aria-label': `Distribuição de ${d.total} equipamentos por categoria`,
          },
          h(
            'div',
            { class: 'donut-center' },
            h('strong', {}, d.total),
            h('span', {}, 'equipamentos'),
          ),
        ),
        h(
          'div',
          { class: 'legend' },
          shown.map((x, i) =>
            h(
              'div',
              { class: 'legend-row' },
              h('span', { class: 'legend-swatch', style: `background:${colors[i]}` }),
              h('span', {}, x.name),
              h('strong', {}, x.count),
            ),
          ),
        ),
      )
    : empty(
        'Seu inventário começa aqui',
        'Cadastre categorias, departamentos e seu primeiro equipamento.',
        'monitor',
      );
  const departmentBars = d.departments.length
    ? h(
        'div',
        { class: 'bar-list' },
        d.departments
          .slice(0, 5)
          .map((x) =>
            h(
              'div',
              { class: 'bar-item' },
              h(
                'div',
                { class: 'bar-label' },
                h('span', {}, x.name),
                h(
                  'strong',
                  {},
                  x.count,
                  ' ',
                  h('span', { class: 'muted' }, `· ${Math.round((x.count / d.total) * 100)}%`),
                ),
              ),
              h(
                'div',
                { class: 'bar-track' },
                h('div', {
                  class: 'bar-fill',
                  style: `width:${(x.count / Math.max(...d.departments.map((y) => y.count))) * 100}%`,
                }),
              ),
            ),
          ),
      )
    : empty(
        'Departamentos em um só lugar',
        'A distribuição será atualizada conforme seu inventário.',
        'building',
      );
  const movements = d.recentMovements.length
    ? table(
        ['Equipamento', 'Movimentação', 'Responsável', 'Data'],
        d.recentMovements.map((x) => [
          assetCell(x),
          h('span', { class: 'badge InUse' }, labels[x.type]),
          h('span', {}, x.employee || x.actor),
          h('span', { class: 'mono' }, datetime(x.createdAt)),
        ]),
      )
    : empty(
        'Nenhuma movimentação recente',
        'Entregas, devoluções e transferências aparecerão nesta linha do tempo.',
        'transfer',
      );
  const maintenance = d.openMaintenances.length
    ? h(
        'div',
        { class: 'maintenance-list' },
        d.openMaintenances.map((x) =>
          h(
            'a',
            { class: 'maintenance-item', href: '#maintenances' },
            h('span', { class: 'device-thumb' }, icon('tool')),
            h(
              'div',
              {},
              h('strong', {}, x.asset),
              h('p', {}, x.problem),
              h('p', { style: 'margin-top:6px' }, `Desde ${datetime(x.createdAt)}`),
            ),
            badge('Open'),
          ),
        ),
      )
    : empty('Tudo em dia', 'Não há equipamentos com manutenção aberta.', 'checkcircle');
  const first = user().name.split(' ')[0];
  return h(
    'div',
    {},
    heading('Dashboard', `Olá, ${first}. Veja como está o patrimônio da sua organização.`, [
      h(
        'span',
        { class: 'date-chip' },
        icon('calendar'),
        new Intl.DateTimeFormat('pt-BR', {
          dateStyle: 'long',
          timeZone: 'America/Sao_Paulo',
        }).format(new Date()),
      ),
      h('a', { class: 'btn primary', href: '#assets?new=1' }, icon('plus'), 'Novo equipamento'),
    ]),
    h(
      'div',
      { class: 'stats' },
      stat(
        'Total de equipamentos',
        d.total,
        'monitor',
        `${money(d.acquisitionValue)} em aquisições`,
        true,
      ),
      stat(
        'Em uso',
        d.inUse,
        'people',
        `${d.total ? Math.round((d.inUse / d.total) * 100) : 0}% do inventário em operação`,
      ),
      stat('Disponíveis', d.available, 'checkcircle', 'Prontos para uma nova entrega'),
      stat('Em manutenção', d.inMaintenance, 'tool', `${d.retired} equipamento(s) baixado(s)`),
    ),
    h(
      'div',
      { class: 'dashboard-grid' },
      panel(
        'Ativos por categoria',
        'Uma visão do seu inventário',
        distribution,
        linkAction('Ver equipamentos', 'assets'),
      ),
      panel(
        'Distribuição por departamento',
        'Onde seus equipamentos estão',
        departmentBars,
        linkAction('Ver todos', 'departments'),
      ),
    ),
    h(
      'div',
      { class: 'dashboard-grid' },
      panel(
        'Últimas movimentações',
        'Cada mudança, registrada',
        movements,
        linkAction('Ver histórico', 'movements'),
      ),
      panel(
        'Manutenções abertas',
        'Acompanhe o que precisa de atenção',
        maintenance,
        linkAction('Ver todas', 'maintenances'),
      ),
    ),
    h(
      'div',
      { class: 'welcome-strip' },
      icon('shield'),
      h(
        'div',
        {},
        h('h3', {}, 'Seu patrimônio tem uma história. Mantenha-a conectada.'),
        h(
          'p',
          {},
          'Registre entregas, acompanhe responsáveis e tenha visibilidade em cada etapa do ciclo de vida.',
        ),
      ),
      linkAction('Explorar inventário', 'assets'),
    ),
  );
}
