(function () {
    'use strict';

    var root = document.querySelector('[data-dashboard]');
    if (!root || typeof Chart === 'undefined') { return; }

    var mode = root.getAttribute('data-dashboard');           // 'institutional' | 'national'
    var dataUrl = root.getAttribute('data-url');
    var charts = {};

    var C = { primary: '#1f4e8c', sky: '#7fa6dc', green: '#2f7d4f', amber: '#d9a21b', purple: '#6f4bbd', brick: '#a93440', grey: '#8a96aa', pale: '#c9d3e4' };
    var SERIES = [C.primary, C.sky, C.green, C.amber, C.purple, C.brick, C.grey, '#3b8ea5', '#b5651d', '#5a6b7f'];
    var PRIORITY = { 'Baja': C.grey, 'Media': C.primary, 'Alta': C.amber, 'Crítica': C.brick, 'Sin clasificar': C.pale };
    var SENTIMENT = { 'Positivo': C.green, 'Neutro': C.grey, 'Negativo': C.amber, 'Muy negativo': C.brick, 'Sin clasificar': C.pale };

    Chart.defaults.font.family = 'Public Sans, system-ui, sans-serif';
    Chart.defaults.color = '#586275';

    var rangeSelect = document.getElementById('dashRange');
    var fromInput = document.getElementById('dashFrom');
    var toInput = document.getElementById('dashTo');
    var institutionSelect = document.getElementById('dashInstitution');
    var applyButton = document.getElementById('dashApply');
    var statusEl = document.getElementById('dashStatus');
    var errorEl = document.getElementById('dashError');

    // ---------------------------------------------------------------- utilidades

    function byId(id) { return document.getElementById(id); }

    function setText(id, text) {
        var node = byId(id);
        if (node) { node.textContent = text; }
    }

    function fmtNumber(n) { return Number(n).toLocaleString('es-DO'); }

    function fmtHours(h) {
        if (h === null || h === undefined) { return '—'; }
        if (h < 1) { return Math.max(1, Math.round(h * 60)) + ' min'; }
        if (h < 48) { return h.toLocaleString('es-DO', { maximumFractionDigits: 1 }) + ' h'; }
        return (h / 24).toLocaleString('es-DO', { maximumFractionDigits: 1 }) + ' días';
    }

    function showError(message) {
        errorEl.textContent = message;
        errorEl.hidden = false;
    }

    function clearError() {
        errorEl.hidden = true;
        errorEl.textContent = '';
    }

    function buildQuery() {
        var params = new URLSearchParams();
        params.set('range', rangeSelect.value);

        if (rangeSelect.value === 'custom') {
            params.set('from', fromInput.value);
            params.set('to', toInput.value);
        }
        if (institutionSelect) { params.set('institutionId', institutionSelect.value); }

        return params.toString();
    }

    function syncCustomRange() {
        var custom = rangeSelect.value === 'custom';
        document.querySelectorAll('[data-custom-range]').forEach(function (n) { n.hidden = !custom; });
    }

    // ---------------------------------------------------------------- gráficas

    // Destruye la gráfica anterior; si no hay datos muestra el mensaje en su lugar.
    function draw(id, config, hasData) {
        var canvas = byId(id);
        var empty = byId(id + 'Empty');
        if (!canvas) { return; }

        if (charts[id]) { charts[id].destroy(); delete charts[id]; }

        canvas.hidden = !hasData;
        if (empty) { empty.hidden = hasData; }
        if (hasData) { charts[id] = new Chart(canvas, config); }
    }

    function sum(items) {
        return items.reduce(function (t, i) { return t + i.count; }, 0);
    }

    function bar(id, items, options) {
        options = options || {};
        var horizontal = options.horizontal !== false;
        var labels = items.map(function (i) { return i.label; });
        var colors = options.colorMap
            ? labels.map(function (l) { return options.colorMap[l] || C.primary; })
            : C.primary;

        draw(id, {
            type: 'bar',
            data: { labels: labels, datasets: [{ data: items.map(function (i) { return i.count; }), backgroundColor: colors, borderRadius: 4 }] },
            options: {
                indexAxis: horizontal ? 'y' : 'x',
                responsive: true,
                maintainAspectRatio: false,
                plugins: { legend: { display: false } },
                scales: horizontal
                    ? { x: { beginAtZero: true, ticks: { precision: 0 } }, y: { grid: { display: false } } }
                    : { y: { beginAtZero: true, ticks: { precision: 0 } }, x: { grid: { display: false } } }
            }
        }, sum(items) > 0);
    }

    function doughnut(id, items, colorMap) {
        var labels = items.map(function (i) { return i.label; });
        var total = sum(items);

        draw(id, {
            type: 'doughnut',
            data: {
                labels: labels,
                datasets: [{
                    data: items.map(function (i) { return i.count; }),
                    backgroundColor: labels.map(function (l, n) { return (colorMap && colorMap[l]) || SERIES[n % SERIES.length]; })
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { position: 'bottom' },
                    tooltip: {
                        callbacks: {
                            label: function (ctx) {
                                var pct = total ? Math.round(ctx.parsed * 1000 / total) / 10 : 0;
                                return ctx.label + ': ' + ctx.parsed + ' (' + pct.toLocaleString('es-DO') + '%)';
                            }
                        }
                    }
                }
            }
        }, total > 0);
    }

    function trend(id, points) {
        var hasData = points.some(function (p) { return p.received > 0; });

        draw(id, {
            type: 'line',
            data: {
                labels: points.map(function (p) { return p.label; }),
                datasets: [
                    { label: 'Reportes recibidos', data: points.map(function (p) { return p.received; }), borderColor: C.primary, backgroundColor: C.primary, tension: 0.25, yAxisID: 'y' },
                    { label: 'Tasa de resolución (%)', data: points.map(function (p) { return p.resolutionRate; }), borderColor: C.green, backgroundColor: C.green, borderDash: [6, 4], tension: 0.25, yAxisID: 'y1' }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                scales: {
                    y: { beginAtZero: true, ticks: { precision: 0 }, title: { display: true, text: 'Reportes' } },
                    y1: { position: 'right', min: 0, max: 100, grid: { drawOnChartArea: false }, title: { display: true, text: '% resueltos' } }
                }
            }
        }, hasData);
    }

    // Nube de términos: el tamaño crece con la frecuencia. Todo con textContent (nada de innerHTML).
    function cloud(items) {
        var host = byId('keywordCloud');
        var empty = byId('keywordCloudEmpty');
        if (!host) { return; }

        host.textContent = '';
        empty.hidden = items.length > 0;
        if (!items.length) { return; }

        var counts = items.map(function (i) { return i.count; });
        var max = Math.max.apply(null, counts);
        var min = Math.min.apply(null, counts);

        items.slice().sort(function (a, b) { return a.term.localeCompare(b.term, 'es'); }).forEach(function (item) {
            var scale = max === min ? 0.5 : (item.count - min) / (max - min);
            var span = document.createElement('span');
            span.className = 'kw';
            span.textContent = item.term;
            span.style.fontSize = (0.9 + scale * 1.7).toFixed(2) + 'rem';
            span.title = item.count + (item.count === 1 ? ' reporte' : ' reportes');
            host.appendChild(span);
        });
    }

    // ---------------------------------------------------------------- institucional

    function renderInstitutional(d) {
        setText('kpiTotal', fmtNumber(d.total));

        setText('kpiFirst', fmtHours(d.sla.avgFirstResponseHours));
        setText('kpiFirstNote', d.sla.withResponse ? 'Sobre ' + fmtNumber(d.sla.withResponse) + ' reportes respondidos' : 'Aún sin respuestas en el periodo');

        setText('kpiClose', fmtHours(d.sla.avgCloseHours));
        setText('kpiCloseNote', d.sla.closed ? 'Sobre ' + fmtNumber(d.sla.closed) + ' reportes cerrados' : 'Aún sin cierres en el periodo');

        bar('chartCategory', d.byCategory);
        bar('chartArea', d.byArea);
        doughnut('chartSource', d.bySource);
        bar('chartPriority', d.byPriority, { horizontal: false, colorMap: PRIORITY });
        doughnut('chartSentiment', d.bySentiment, SENTIMENT);
        trend('chartTrend', d.trend);
        cloud(d.keywords);
    }

    // ---------------------------------------------------------------- nacional

    function cell(row, text, className) {
        var td = document.createElement('td');
        if (className) { td.className = className; }
        td.textContent = text;
        row.appendChild(td);
        return td;
    }

    function renderNational(d) {
        setText('kpiTotal', fmtNumber(d.total));

        var body = byId('rankingBody');
        body.textContent = '';

        if (!d.ranking.length) {
            var emptyRow = document.createElement('tr');
            var emptyCell = cell(emptyRow, 'Todavía no hay instituciones activas.', 'text-center text-body-secondary py-4');
            emptyCell.colSpan = 7;
            body.appendChild(emptyRow);
        }

        d.ranking.forEach(function (r) {
            var tr = document.createElement('tr');
            cell(tr, r.acronym ? r.institution + ' (' + r.acronym + ')' : r.institution, 'user-cell-name');
            cell(tr, fmtNumber(r.total), 'text-end');
            cell(tr, r.total ? r.resolvedPercent.toLocaleString('es-DO') + '%' : '—', 'text-end');
            cell(tr, fmtHours(r.avgFirstResponseHours), 'text-end text-nowrap');
            cell(tr, fmtHours(r.avgCloseHours), 'text-end text-nowrap');
            cell(tr, r.predominantSentiment || '—');

            var actions = cell(tr, '', 'text-end');
            var link = document.createElement('a');
            link.className = 'btn btn-sm btn-outline-primary';
            link.textContent = 'Ver indicadores';
            link.href = root.getAttribute('data-institutional-url') + '?institutionId=' + encodeURIComponent(r.institutionId);
            actions.appendChild(link);

            body.appendChild(tr);
        });

        bar('chartCategories', d.topCategories);
        cloud(d.topKeywords);

        var list = byId('alertList');
        list.textContent = '';
        byId('alertListEmpty').hidden = d.alerts.length > 0;

        d.alerts.forEach(function (a) {
            var li = document.createElement('li');

            var term = document.createElement('span');
            term.className = 'term';
            term.textContent = a.term;

            var meta = document.createElement('span');
            meta.className = 'meta';
            var growth = a.growthPercent === null ? 'nuevo esta semana' : '+' + a.growthPercent.toLocaleString('es-DO') + '%';
            meta.textContent = a.thisWeek + ' esta semana vs ' + a.previousWeek + ' la anterior (' + growth + ') · ' + a.institutions + ' instituciones';

            li.appendChild(term);
            li.appendChild(meta);
            list.appendChild(li);
        });
    }

    // ---------------------------------------------------------------- carga

    var loadId = 0;

    function load() {
        clearError();

        if (rangeSelect.value === 'custom' && (!fromInput.value || !toInput.value)) {
            showError('Elige las fechas "Desde" y "Hasta".');
            return;
        }
        if (rangeSelect.value === 'custom' && fromInput.value > toInput.value) {
            showError('La fecha inicial no puede ser posterior a la final.');
            return;
        }

        var current = ++loadId;   // si el usuario cambia el filtro rápido, solo vale la última respuesta
        statusEl.textContent = 'Cargando…';
        applyButton.disabled = true;

        fetch(dataUrl + '?' + buildQuery(), { credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
            .then(function (response) {
                if (response.status === 401 || response.status === 403) {
                    throw new Error('Tu sesión terminó o no tienes acceso. Inicia sesión de nuevo.');
                }
                if (!response.ok) {
                    throw new Error('No se pudieron cargar los indicadores.');
                }
                return response.json();
            })
            .then(function (data) {
                if (current !== loadId) { return; }
                if (mode === 'national') { renderNational(data); } else { renderInstitutional(data); }
                statusEl.textContent = 'Actualizado ' + new Date().toLocaleTimeString('es-DO', { hour: '2-digit', minute: '2-digit' });
            })
            .catch(function (error) {
                if (current !== loadId) { return; }
                statusEl.textContent = '';
                showError(error.message);
            })
            .finally(function () {
                if (current === loadId) { applyButton.disabled = false; }
            });
    }

    rangeSelect.addEventListener('change', function () {
        syncCustomRange();
        if (rangeSelect.value !== 'custom') { load(); }
    });
    applyButton.addEventListener('click', load);
    if (institutionSelect) { institutionSelect.addEventListener('change', load); }

    syncCustomRange();
    load();
})();
