(function () {
    'use strict';

    var root = document.querySelector('[data-dashboard]');
    if (!root || typeof Chart === 'undefined') { return; }

    var mode = root.getAttribute('data-dashboard');           // 'institutional' | 'national'
    var dataUrl = root.getAttribute('data-url');
    var charts = {};
    var lastData = null;

    function isDark() {
        return document.documentElement.getAttribute('data-console-theme') === 'dark';
    }

    function themePalette() {
        var dark = isDark();
        return {
            text: dark ? '#94a3b8' : '#586275',
            heading: dark ? '#f1f5f9' : '#16233b',
            grid: dark ? 'rgba(255, 255, 255, 0.07)' : 'rgba(22, 35, 59, 0.06)',
            cardBg: dark ? '#121c30' : '#ffffff'
        };
    }

    function syncChartDefaults() {
        var t = themePalette();
        Chart.defaults.font.family = 'Public Sans, system-ui, sans-serif';
        Chart.defaults.color = t.text;
        Chart.defaults.animation = { duration: 650, easing: 'easeOutQuart' };
        Chart.defaults.plugins.tooltip.backgroundColor = isDark() ? 'rgba(15, 23, 42, 0.96)' : 'rgba(22, 35, 59, 0.94)';
        Chart.defaults.plugins.tooltip.borderColor = isDark() ? 'rgba(255, 255, 255, 0.12)' : 'transparent';
        Chart.defaults.plugins.tooltip.borderWidth = isDark() ? 1 : 0;
        Chart.defaults.plugins.tooltip.padding = 10;
        Chart.defaults.plugins.tooltip.cornerRadius = 8;
        Chart.defaults.plugins.tooltip.titleFont = { weight: '600', size: 12 };
        Chart.defaults.plugins.tooltip.bodyFont = { size: 12 };
    }

    var C = {
        primary: '#1f4e8c',
        royal: '#2f6bc4',
        sky: '#5b9bd5',
        teal: '#2b8a78',
        green: '#2f7d4f',
        amber: '#d99b1b',
        purple: '#6f4bbd',
        brick: '#a93440',
        grey: '#8a96aa',
        pale: '#cbd5e1'
    };

    var SERIES = [C.primary, C.teal, C.purple, C.amber, C.sky, C.brick, '#3b8ea5', '#d97706', '#4f46e5', '#64748b'];
    var PRIORITY = { 'Baja': C.grey, 'Media': C.royal, 'Alta': C.amber, 'Crítica': C.brick, 'Sin clasificar': C.pale };
    var SENTIMENT = { 'Positivo': C.green, 'Neutro': C.grey, 'Negativo': C.amber, 'Muy negativo': C.brick, 'Sin clasificar': C.pale };
    var SENTIMENT_ORDER = ['Positivo', 'Neutro', 'Negativo', 'Muy negativo', 'Sin clasificar'];
    var DAYS = ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'];

    syncChartDefaults();

    // Texto centrado en gráficas de dona.
    var centerTextPlugin = {
        id: 'dashCenterText',
        afterDraw: function (chart) {
            var cfg = chart.options && chart.options.plugins && chart.options.plugins.dashCenterText;
            if (!cfg || !cfg.value) { return; }

            var meta = chart.getDatasetMeta(0);
            if (!meta || !meta.data || !meta.data.length) { return; }

            var t = themePalette();
            var ctx = chart.ctx;
            var x = meta.data[0].x;
            var y = meta.data[0].y;

            ctx.save();
            ctx.textAlign = 'center';
            ctx.textBaseline = 'middle';

            ctx.font = '700 1.5rem "Source Serif 4", Georgia, serif';
            ctx.fillStyle = t.heading;
            ctx.fillText(cfg.value, x, y - 8);

            if (cfg.label) {
                ctx.font = '600 0.68rem "Public Sans", sans-serif';
                ctx.fillStyle = t.text;
                ctx.fillText(cfg.label.toUpperCase(), x, y + 14);
            }
            ctx.restore();
        }
    };

    // Valor encima de cada barra vertical.
    var valueLabelsPlugin = {
        id: 'dashValueLabels',
        afterDatasetsDraw: function (chart) {
            var cfg = chart.options && chart.options.plugins && chart.options.plugins.dashValueLabels;
            if (!cfg || !cfg.show) { return; }

            var meta = chart.getDatasetMeta(0);
            var ds = chart.data.datasets[0];
            var ctx = chart.ctx;

            ctx.save();
            ctx.font = '700 12px "Public Sans", sans-serif';
            ctx.fillStyle = themePalette().heading;
            ctx.textAlign = 'center';
            ctx.textBaseline = 'bottom';
            meta.data.forEach(function (el, i) {
                if (ds.data[i]) { ctx.fillText(fmtNumber(ds.data[i]), el.x, el.y - 6); }
            });
            ctx.restore();
        }
    };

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

    function setBadge(id, text) {
        var badge = byId(id + 'Badge');
        if (!badge) { return; }
        if (!text) {
            badge.hidden = true;
            badge.textContent = '';
        } else {
            badge.textContent = text;
            badge.hidden = false;
        }
    }

    function fmtNumber(n) { return Number(n).toLocaleString('es-DO'); }

    function fmtPct(n) { return (Math.round(n * 10) / 10).toLocaleString('es-DO') + '%'; }

    function fmtHours(h) {
        if (h === null || h === undefined) { return '—'; }
        if (h < 1) { return Math.max(1, Math.round(h * 60)) + ' min'; }
        if (h < 48) { return h.toLocaleString('es-DO', { maximumFractionDigits: 1 }) + ' h'; }
        return (h / 24).toLocaleString('es-DO', { maximumFractionDigits: 1 }) + ' días';
    }

    function makeLinearGradient(canvas, vertical, colorStart, colorEnd) {
        var ctx = canvas.getContext('2d');
        var grad = vertical
            ? ctx.createLinearGradient(0, 0, 0, canvas.height || 280)
            : ctx.createLinearGradient(0, 0, canvas.width || 420, 0);
        grad.addColorStop(0, colorStart);
        grad.addColorStop(1, colorEnd);
        return grad;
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

    function sum(items) {
        return items.reduce(function (t, i) { return t + i.count; }, 0);
    }

    function el(tag, className, text) {
        var node = document.createElement(tag);
        if (className) { node.className = className; }
        if (text !== undefined) { node.textContent = text; }
        return node;
    }

    // ---------------------------------------------------------------- gráficas Chart.js

    function draw(id, config, hasData, badgeLabel) {
        var canvas = byId(id);
        var empty = byId(id + 'Empty');
        if (!canvas) { return; }

        if (charts[id]) { charts[id].destroy(); delete charts[id]; }

        canvas.hidden = !hasData;
        if (empty) { empty.hidden = hasData; }
        setBadge(id, hasData ? badgeLabel : '');

        if (hasData) { charts[id] = new Chart(canvas, config); }
    }

    function bar(id, items, options) {
        options = options || {};
        var canvas = byId(id);
        var horizontal = options.horizontal !== false;
        var labels = items.map(function (i) { return i.label; });
        var total = sum(items);

        var bg;
        if (options.colorMap) {
            bg = labels.map(function (l) { return options.colorMap[l] || C.primary; });
        } else if (canvas) {
            bg = makeLinearGradient(canvas, !horizontal, '#1f4e8c', '#3b8ea5');
        } else {
            bg = C.primary;
        }

        draw(id, {
            type: 'bar',
            data: {
                labels: labels,
                datasets: [{
                    label: 'Reportes',
                    data: items.map(function (i) { return i.count; }),
                    backgroundColor: bg,
                    borderRadius: 8,
                    borderSkipped: false,
                    maxBarThickness: horizontal ? 22 : 44
                }]
            },
            plugins: [valueLabelsPlugin],
            options: {
                indexAxis: horizontal ? 'y' : 'x',
                responsive: true,
                maintainAspectRatio: false,
                layout: { padding: { top: horizontal ? 0 : 22 } },
                plugins: {
                    legend: { display: false },
                    dashValueLabels: { show: !horizontal },
                    tooltip: {
                        callbacks: {
                            label: function (ctx) {
                                var val = horizontal ? ctx.parsed.x : ctx.parsed.y;
                                var pct = total ? Math.round(val * 1000 / total) / 10 : 0;
                                return ' ' + fmtNumber(val) + ' reportes (' + pct.toLocaleString('es-DO') + '%)';
                            }
                        }
                    }
                },
                scales: horizontal
                    ? {
                        x: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: themePalette().grid }, border: { display: false } },
                        y: { grid: { display: false }, border: { display: false } }
                    }
                    : {
                        y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: themePalette().grid }, border: { display: false } },
                        x: { grid: { display: false }, border: { display: false } }
                    }
            }
        }, total > 0, options.badge || 'Barras');
    }

    function doughnut(id, items, colorMap) {
        var labels = items.map(function (i) { return i.label; });
        var total = sum(items);

        var topItem = items.slice().sort(function (a, b) { return b.count - a.count; })[0];
        var centerLabel = topItem && total ? Math.round((topItem.count * 100) / total) + '%' : '';

        var t = themePalette();
        draw(id, {
            type: 'doughnut',
            data: {
                labels: labels,
                datasets: [{
                    data: items.map(function (i) { return i.count; }),
                    backgroundColor: labels.map(function (l, n) { return (colorMap && colorMap[l]) || SERIES[n % SERIES.length]; }),
                    borderColor: t.cardBg,
                    borderWidth: 3,
                    borderRadius: 6,
                    spacing: 2,
                    hoverOffset: 6
                }]
            },
            plugins: [centerTextPlugin],
            options: {
                responsive: true,
                maintainAspectRatio: false,
                cutout: '72%',
                plugins: {
                    legend: { position: 'bottom', labels: { boxWidth: 10, boxHeight: 10, usePointStyle: true, pointStyle: 'rectRounded', padding: 14 } },
                    dashCenterText: {
                        value: centerLabel,
                        label: topItem ? topItem.label : ''
                    },
                    tooltip: {
                        callbacks: {
                            label: function (ctx) {
                                var pct = total ? Math.round(ctx.parsed * 1000 / total) / 10 : 0;
                                return ' ' + ctx.label + ': ' + fmtNumber(ctx.parsed) + ' (' + pct.toLocaleString('es-DO') + '%)';
                            }
                        }
                    }
                }
            }
        }, total > 0, 'Dona');
    }

    // Barras (volumen) + línea suave con área (tasa de resolución).
    function trend(id, points) {
        var hasData = points.some(function (p) { return p.received > 0; });
        var canvas = byId(id);
        var lineGrad = canvas ? makeLinearGradient(canvas, true, 'rgba(43, 138, 120, 0.28)', 'rgba(43, 138, 120, 0.0)') : 'rgba(43, 138, 120, 0.12)';
        var barGrad = canvas ? makeLinearGradient(canvas, true, 'rgba(31, 78, 140, 0.9)', 'rgba(47, 107, 196, 0.3)') : C.primary;

        draw(id, {
            type: 'bar',
            data: {
                labels: points.map(function (p) { return p.label; }),
                datasets: [
                    {
                        type: 'line',
                        label: 'Tasa de resolución (%)',
                        data: points.map(function (p) { return p.resolutionRate; }),
                        borderColor: C.teal,
                        backgroundColor: lineGrad,
                        fill: true,
                        borderWidth: 2.5,
                        pointRadius: 0,
                        pointHoverRadius: 6,
                        pointHoverBackgroundColor: '#fff',
                        pointHoverBorderColor: C.teal,
                        pointHoverBorderWidth: 2,
                        tension: 0.38,
                        yAxisID: 'y1',
                        order: 1
                    },
                    {
                        type: 'bar',
                        label: 'Reportes recibidos',
                        data: points.map(function (p) { return p.received; }),
                        backgroundColor: barGrad,
                        borderRadius: 8,
                        borderSkipped: false,
                        maxBarThickness: 30,
                        yAxisID: 'y',
                        order: 2
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: { position: 'top', align: 'end', labels: { boxWidth: 10, boxHeight: 10, usePointStyle: true, pointStyle: 'rectRounded', padding: 14 } }
                },
                scales: {
                    x: { grid: { display: false }, border: { display: false } },
                    y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: themePalette().grid }, border: { display: false } },
                    y1: { position: 'right', min: 0, max: 100, grid: { drawOnChartArea: false }, border: { display: false }, ticks: { callback: function (v) { return v + '%'; } } }
                }
            }
        }, hasData, 'Mixta');
    }

    // Mini línea en la tarjeta de KPI (reportes recibidos por mes).
    function sparkline(id, points) {
        var canvas = byId(id);
        if (!canvas) { return; }

        if (charts[id]) { charts[id].destroy(); delete charts[id]; }

        var hasData = points.some(function (p) { return p.received > 0; });
        canvas.hidden = !hasData;
        if (!hasData) { return; }

        charts[id] = new Chart(canvas, {
            type: 'line',
            data: {
                labels: points.map(function (p) { return p.label; }),
                datasets: [{
                    data: points.map(function (p) { return p.received; }),
                    borderColor: C.royal,
                    backgroundColor: makeLinearGradient(canvas, true, 'rgba(47, 107, 196, 0.25)', 'rgba(47, 107, 196, 0)'),
                    fill: true,
                    borderWidth: 2,
                    pointRadius: 0,
                    pointHoverRadius: 4,
                    tension: 0.4
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: { duration: 500 },
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: { display: false },
                    tooltip: { callbacks: { label: function (ctx) { return ' ' + fmtNumber(ctx.parsed.y) + ' reportes'; } } }
                },
                scales: { x: { display: false }, y: { display: false, beginAtZero: true } },
                layout: { padding: 2 }
            }
        });
    }

    // ---------------------------------------------------------------- componentes HTML

    // Ranking con barras de progreso: más legible que una gráfica para listas largas.
    function ranked(id, items, options) {
        options = options || {};
        var host = byId(id);
        var empty = byId(id + 'Empty');
        if (!host) { return; }

        var total = sum(items);
        var data = items.slice().sort(function (a, b) { return b.count - a.count; }).slice(0, options.max || 8);
        var max = data.length ? data[0].count : 0;

        host.textContent = '';
        host.hidden = total === 0;
        if (empty) { empty.hidden = total > 0; }
        if (!total) { return; }

        data.forEach(function (item, idx) {
            var pct = total ? (item.count * 100) / total : 0;

            var row = el('li', 'rank-row');
            var top = el('div', 'rank-top');
            var name = el('span', 'rank-name');
            name.appendChild(el('span', 'rank-pos', String(idx + 1)));
            var label = el('span', 'rank-label', item.label);
            label.title = item.label;
            name.appendChild(label);

            var value = el('span', 'rank-val', fmtNumber(item.count));
            value.appendChild(el('small', null, fmtPct(pct)));

            top.appendChild(name);
            top.appendChild(value);

            var track = el('div', 'rank-track');
            var fill = el('div', 'rank-fill');
            fill.style.width = '0%';
            track.appendChild(fill);

            row.appendChild(top);
            row.appendChild(track);
            host.appendChild(row);

            requestAnimationFrame(function () {
                requestAnimationFrame(function () { fill.style.width = (max ? (item.count * 100) / max : 0) + '%'; });
            });
        });
    }

    // Barra apilada al 100 % + leyenda; resume el ánimo ciudadano en un número.
    function sentimentBar(id, items) {
        var host = byId(id);
        var empty = byId(id + 'Empty');
        if (!host) { return; }

        var total = sum(items);
        host.textContent = '';
        host.hidden = total === 0;
        if (empty) { empty.hidden = total > 0; }
        if (!total) { return; }

        var ordered = SENTIMENT_ORDER.map(function (name) {
            return items.filter(function (i) { return i.label === name && i.count > 0; })[0];
        }).filter(Boolean);

        var negative = items.reduce(function (acc, i) {
            return (i.label === 'Negativo' || i.label === 'Muy negativo') ? acc + i.count : acc;
        }, 0);

        var headline = el('p', 'seg-headline');
        headline.appendChild(el('strong', null, fmtPct((negative * 100) / total)));
        headline.appendChild(document.createTextNode(' de los reportes con sentimiento negativo'));
        host.appendChild(headline);

        var bar = el('div', 'seg-bar');
        bar.setAttribute('role', 'img');
        bar.setAttribute('aria-label', ordered.map(function (i) { return i.label + ': ' + fmtNumber(i.count); }).join(', '));
        ordered.forEach(function (i) {
            var seg = el('span', 'seg');
            seg.style.flexGrow = i.count;
            seg.style.background = SENTIMENT[i.label];
            seg.title = i.label + ': ' + fmtNumber(i.count);
            bar.appendChild(seg);
        });
        host.appendChild(bar);

        var legend = el('ul', 'seg-legend');
        ordered.forEach(function (i) {
            var li = el('li');
            var dot = el('span', 'seg-dot');
            dot.style.background = SENTIMENT[i.label];
            li.appendChild(dot);
            li.appendChild(el('span', 'seg-name', i.label));
            li.appendChild(el('span', 'seg-count', fmtNumber(i.count) + ' · ' + fmtPct((i.count * 100) / total)));
            legend.appendChild(li);
        });
        host.appendChild(legend);
    }

    // Mapa de calor día de la semana × hora. Espera cells = [{ day: 0..6 (lunes = 0), hour: 0..23, count }].
    function heatmap(cells) {
        var host = byId('heatmap');
        var empty = byId('heatmapEmpty');
        var summary = byId('heatmapSummary');
        if (!host) { return; }

        var grid = [];
        for (var d = 0; d < 7; d++) { grid.push(new Array(24).fill(0)); }

        var total = 0;
        (cells || []).forEach(function (c) {
            if (c.day >= 0 && c.day < 7 && c.hour >= 0 && c.hour < 24) {
                grid[c.day][c.hour] += c.count;
                total += c.count;
            }
        });

        host.textContent = '';
        host.hidden = total === 0;
        if (empty) { empty.hidden = total > 0; }
        if (summary) { summary.textContent = ''; }
        setBadge('heatmap', total ? 'Hora local (RD)' : '');
        if (!total) { return; }

        var max = 0, peakDay = 0, peakHour = 0;
        grid.forEach(function (row, dIdx) {
            row.forEach(function (v, h) {
                if (v > max) { max = v; peakDay = dIdx; peakHour = h; }
            });
        });

        function hh(h) { return (h < 10 ? '0' : '') + h + ':00'; }

        var wrap = el('div', 'heat');

        wrap.appendChild(el('span', 'heat-corner'));
        for (var h = 0; h < 24; h++) {
            wrap.appendChild(el('span', 'heat-hour', h % 3 === 0 ? String(h) : ''));
        }

        grid.forEach(function (row, dIdx) {
            wrap.appendChild(el('span', 'heat-day', DAYS[dIdx]));
            row.forEach(function (v, hour) {
                var cell = el('span', 'heat-cell');
                cell.style.setProperty('--v', max ? Math.sqrt(v / max).toFixed(3) : 0);
                cell.title = DAYS[dIdx] + ' ' + hh(hour) + ': ' + fmtNumber(v) + (v === 1 ? ' reporte' : ' reportes');
                wrap.appendChild(cell);
            });
        });

        host.appendChild(wrap);

        if (summary) {
            summary.textContent = 'Hora pico: ' + DAYS[peakDay] + ' a las ' + hh(peakHour) + ' (' + fmtNumber(max) + (max === 1 ? ' reporte' : ' reportes') + ').';
        }
    }

    // Nube de términos tipo badges con conteo.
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

        items.slice().sort(function (a, b) { return b.count - a.count; }).forEach(function (item) {
            var scale = max === min ? 0.5 : (item.count - min) / (max - min);
            var span = document.createElement('span');
            span.className = 'kw' + (scale >= 0.65 ? ' kw-hot' : (scale >= 0.3 ? ' kw-mid' : ''));
            span.style.fontSize = (0.82 + scale * 0.38).toFixed(2) + 'rem';
            span.title = item.count + (item.count === 1 ? ' reporte' : ' reportes');

            var labelNode = document.createTextNode(item.term);
            var countBadge = document.createElement('span');
            countBadge.className = 'kw-count';
            countBadge.textContent = fmtNumber(item.count);

            span.appendChild(labelNode);
            span.appendChild(countBadge);
            host.appendChild(span);
        });
    }

    // ---------------------------------------------------------------- institucional

    function renderInstitutional(d) {
        setText('kpiTotal', fmtNumber(d.total));
        sparkline('sparkTotal', d.trend || []);

        setText('kpiFirst', fmtHours(d.sla.avgFirstResponseHours));
        setText('kpiFirstNote', d.sla.withResponse ? 'Sobre ' + fmtNumber(d.sla.withResponse) + ' reportes respondidos' : 'Aún sin respuestas en el periodo');

        setText('kpiClose', fmtHours(d.sla.avgCloseHours));
        setText('kpiCloseNote', d.sla.closed ? 'Sobre ' + fmtNumber(d.sla.closed) + ' reportes cerrados' : 'Aún sin cierres en el periodo');

        var highCount = (d.byPriority || []).reduce(function (acc, p) {
            return (p.label === 'Alta' || p.label === 'Crítica') ? acc + p.count : acc;
        }, 0);
        var highPct = d.total ? Math.round((highCount * 100) / d.total) : 0;
        setText('kpiCritical', fmtNumber(highCount));
        setText('kpiCriticalNote', d.total ? highPct + '% del total en el periodo' : 'Sin reportes en el periodo');

        trend('chartTrend', d.trend);
        sentimentBar('sentimentBar', d.bySentiment);
        ranked('rankCategory', d.byCategory, { max: 8 });
        ranked('rankArea', d.byArea, { max: 8 });
        heatmap(d.heatmap);
        bar('chartPriority', d.byPriority, { horizontal: false, colorMap: PRIORITY, badge: 'Severidad' });
        doughnut('chartSource', d.bySource);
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

    function sentimentClass(label) {
        if (label === 'Positivo') { return 'sent-pill sent-pos'; }
        if (label === 'Negativo') { return 'sent-pill sent-neg'; }
        if (label === 'Muy negativo') { return 'sent-pill sent-vneg'; }
        return 'sent-pill sent-neu';
    }

    // Mapa de calor: instituciones × indicadores usando los datos ya presentes en d.ranking.
    function institutionHeatmap(ranking) {
        var host = byId('instHeatmap');
        var empty = byId('instHeatmapEmpty');
        var foot = byId('instHeatmapFoot');
        var summary = byId('instHeatmapSummary');
        if (!host) { return; }

        var rows = ranking || [];
        host.textContent = '';
        host.hidden = rows.length === 0;
        if (empty) { empty.hidden = rows.length > 0; }
        if (foot) { foot.hidden = rows.length === 0; }
        setBadge('instHeatmap', rows.length ? rows.length + ' entidades' : '');
        if (!rows.length) { return; }

        var maxTotal = Math.max.apply(null, [1].concat(rows.map(function (r) { return r.total || 0; })));
        var maxFirst = Math.max.apply(null, [0].concat(rows.map(function (r) { return r.avgFirstResponseHours || 0; })));
        var maxClose = Math.max.apply(null, [0].concat(rows.map(function (r) { return r.avgCloseHours || 0; })));

        var wrap = el('div', 'inst-heat');
        ['Institución', 'Reportes', '% Resuelto', '1.ª respuesta', 'Cierre', 'Sentimiento'].forEach(function (h) {
            wrap.appendChild(el('div', 'inst-heat-head', h));
        });

        function addCell(text, tone, v, title) {
            var c = el('div', 'inst-heat-cell ' + tone, text);
            if (v !== null && v !== undefined) { c.style.setProperty('--v', v.toFixed(3)); }
            if (title) { c.title = title; }
            wrap.appendChild(c);
        }

        function timeTone(hours, maxHours) {
            if (hours === null || hours === undefined) { return ['—', 'is-empty', 0]; }
            var ratio = maxHours > 0 ? hours / maxHours : 0;
            var score = 1 - ratio;
            var tone = score >= 0.65 ? 'is-good' : (score >= 0.35 ? 'is-mid' : 'is-bad');
            return [fmtHours(hours), tone, score];
        }

        function sentimentTone(label) {
            if (!label) { return ['—', 'is-empty', 0]; }
            if (label === 'Positivo') { return [label, 'is-good', 1]; }
            if (label === 'Neutro') { return [label, 'is-neu', 0.5]; }
            if (label === 'Negativo') { return [label, 'is-mid', 0.5]; }
            if (label === 'Muy negativo') { return [label, 'is-bad', 1]; }
            return [label, 'is-neu', 0.5];
        }

        rows.forEach(function (r) {
            var label = r.acronym ? r.acronym : r.institution;
            var nameEl = el('a', 'inst-heat-name', label);
            nameEl.href = root.getAttribute('data-institutional-url') + '?institutionId=' + encodeURIComponent(r.institutionId);
            nameEl.title = r.institution + ' — Ver indicadores';
            wrap.appendChild(nameEl);

            var volV = r.total > 0 ? Math.sqrt(r.total / maxTotal) : 0;
            addCell(fmtNumber(r.total), r.total > 0 ? 'is-vol' : 'is-empty', volV, r.institution + ' · Reportes: ' + fmtNumber(r.total));

            if (r.total > 0) {
                var resTone = r.resolvedPercent >= 70 ? 'is-good' : (r.resolvedPercent >= 40 ? 'is-mid' : 'is-bad');
                addCell(fmtPct(r.resolvedPercent), resTone, r.resolvedPercent / 100, r.institution + ' · Resuelto: ' + fmtPct(r.resolvedPercent));
            } else {
                addCell('—', 'is-empty', 0, r.institution + ' · Sin reportes');
            }

            var first = timeTone(r.avgFirstResponseHours, maxFirst);
            addCell(first[0], first[1], first[2], r.institution + ' · 1.ª respuesta: ' + first[0]);

            var close = timeTone(r.avgCloseHours, maxClose);
            addCell(close[0], close[1], close[2], r.institution + ' · Cierre: ' + close[0]);

            var sent = sentimentTone(r.predominantSentiment);
            addCell(sent[0], sent[1], sent[2], r.institution + ' · Sentimiento: ' + sent[0]);
        });

        host.appendChild(wrap);
        if (summary) {
            summary.textContent = fmtNumber(rows.length) + ' instituciones comparadas en 5 indicadores clave.';
        }
    }

    function renderNational(d) {
        setText('kpiTotal', fmtNumber(d.total));
        setText('kpiInstitutions', fmtNumber((d.ranking || []).length));
        setText('kpiAlerts', fmtNumber((d.alerts || []).length));

        var totalWeighted = 0;
        var sumReports = 0;
        (d.ranking || []).forEach(function (r) {
            if (r.total > 0) {
                totalWeighted += r.resolvedPercent * r.total;
                sumReports += r.total;
            }
        });
        var globalRate = sumReports > 0 ? Math.round(totalWeighted / sumReports) + '%' : '—';
        setText('kpiResolvedRate', globalRate);

        var body = byId('rankingBody');
        body.textContent = '';

        if (!d.ranking.length) {
            var emptyRow = document.createElement('tr');
            var emptyCell = cell(emptyRow, 'Todavía no hay instituciones activas.', 'text-center text-body-secondary py-4');
            emptyCell.colSpan = 7;
            body.appendChild(emptyRow);
        }

        d.ranking.forEach(function (r, idx) {
            var tr = document.createElement('tr');

            var nameCell = cell(tr, '', 'user-cell-name');
            var rankBadge = document.createElement('span');
            rankBadge.className = 'rank-badge' + (idx < 3 ? ' rank-badge-' + (idx + 1) : '');
            rankBadge.textContent = '#' + (idx + 1);
            nameCell.appendChild(rankBadge);
            nameCell.appendChild(document.createTextNode(r.acronym ? r.institution + ' (' + r.acronym + ')' : r.institution));

            cell(tr, fmtNumber(r.total), 'text-end fw-semibold');

            var resCell = cell(tr, '', 'text-end');
            if (r.total) {
                var meter = document.createElement('div');
                meter.className = 'res-meter';
                var track = document.createElement('div');
                track.className = 'res-track';
                var fill = document.createElement('div');
                fill.className = 'res-fill';
                fill.style.width = Math.min(100, Math.max(0, r.resolvedPercent)) + '%';
                fill.style.background = r.resolvedPercent >= 70 ? C.green : (r.resolvedPercent >= 40 ? C.amber : C.brick);
                track.appendChild(fill);
                var pctText = document.createElement('span');
                pctText.textContent = r.resolvedPercent.toLocaleString('es-DO') + '%';
                meter.appendChild(track);
                meter.appendChild(pctText);
                resCell.appendChild(meter);
            } else {
                resCell.textContent = '—';
            }

            cell(tr, fmtHours(r.avgFirstResponseHours), 'text-end text-nowrap');
            cell(tr, fmtHours(r.avgCloseHours), 'text-end text-nowrap');

            var sentCell = cell(tr, '');
            if (r.predominantSentiment) {
                var pill = document.createElement('span');
                pill.className = sentimentClass(r.predominantSentiment);
                pill.textContent = r.predominantSentiment;
                sentCell.appendChild(pill);
            } else {
                sentCell.textContent = '—';
            }

            var actions = cell(tr, '', 'text-end');
            var link = document.createElement('a');
            link.className = 'btn btn-sm btn-outline-primary';
            link.textContent = 'Ver indicadores';
            link.href = root.getAttribute('data-institutional-url') + '?institutionId=' + encodeURIComponent(r.institutionId);
            actions.appendChild(link);

            body.appendChild(tr);
        });

        bar('chartCategories', d.topCategories, { horizontal: true, badge: 'Ranking' });
        cloud(d.topKeywords);
        institutionHeatmap(d.ranking);

        var list = byId('alertList');
        list.textContent = '';
        byId('alertListEmpty').hidden = d.alerts.length > 0;

        d.alerts.forEach(function (a) {
            var li = document.createElement('li');

            var top = document.createElement('div');
            top.className = 'alert-top';

            var term = document.createElement('span');
            term.className = 'term';
            term.textContent = a.term;

            var growthBadge = document.createElement('span');
            growthBadge.className = 'growth-pill';
            growthBadge.textContent = a.growthPercent === null ? 'Nuevo' : '+' + a.growthPercent.toLocaleString('es-DO') + '%';

            top.appendChild(term);
            top.appendChild(growthBadge);

            var meta = document.createElement('span');
            meta.className = 'meta';
            meta.textContent = a.thisWeek + ' esta semana vs ' + a.previousWeek + ' la anterior · ' + a.institutions + ' instituciones';

            li.appendChild(top);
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

        var current = ++loadId;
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
                lastData = data;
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

    document.addEventListener('rc:themechange', function () {
        syncChartDefaults();
        if (lastData) {
            if (mode === 'national') { renderNational(lastData); } else { renderInstitutional(lastData); }
        }
    });

    var compButtons = document.querySelectorAll('[data-comp-view]');
    if (compButtons.length) {
        compButtons.forEach(function (btn) {
            btn.addEventListener('click', function () {
                var view = btn.getAttribute('data-comp-view');
                var tableView = byId('compTableView');
                var heatView = byId('compHeatmapView');
                if (tableView) { tableView.hidden = view !== 'table'; }
                if (heatView) { heatView.hidden = view !== 'heatmap'; }
                compButtons.forEach(function (b) {
                    var active = b === btn;
                    b.classList.toggle('is-active', active);
                    b.setAttribute('aria-pressed', active ? 'true' : 'false');
                });
            });
        });
    }

    syncCustomRange();
    load();
})();
