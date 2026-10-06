(function () {
    'use strict';

    var typeEl = document.getElementById('SourceType');
    if (!typeEl) { return; }

    var freq = document.getElementById('ExtractionFrequencyMinutes');
    var hint = document.getElementById('freqHint');
    var panels = document.querySelectorAll('[data-source-panel]');

    function minFor() {
        var el = typeEl.tagName === 'SELECT' ? typeEl.options[typeEl.selectedIndex] : typeEl;
        return parseInt(el.getAttribute('data-min') || '1', 10);
    }

    // Muestra solo el panel del tipo elegido; los campos de los demás no se envían.
    function sync() {
        var type = typeEl.value;

        panels.forEach(function (panel) {
            var active = panel.getAttribute('data-source-panel') === type;
            panel.hidden = !active;
            panel.querySelectorAll('input, select, textarea').forEach(function (field) {
                field.disabled = !active;
            });
        });

        var min = minFor();
        if (freq) {
            freq.min = min;
            if (parseInt(freq.value || '0', 10) < min) { freq.value = min; }
        }
        if (hint) { hint.textContent = 'Mínimo ' + min + ' minutos para este tipo.'; }
    }

    typeEl.addEventListener('change', sync);
    sync();

    var button = document.getElementById('testConnection');
    var output = document.getElementById('testResult');

    if (button && output) {
        button.addEventListener('click', function () {
            var form = button.closest('form');

            output.className = 'small text-body-secondary';
            output.textContent = 'Probando conexión…';
            button.disabled = true;

            fetch(button.getAttribute('data-test-url'), { method: 'POST', body: new FormData(form) })
                .then(function (response) { return response.json(); })
                .then(function (data) {
                    output.textContent = data.message;
                    output.className = 'small ' + (data.ok ? 'text-success' : 'text-danger');
                })
                .catch(function () {
                    output.textContent = 'No se pudo realizar la prueba.';
                    output.className = 'small text-danger';
                })
                .finally(function () { button.disabled = false; });
        });
    }
})();