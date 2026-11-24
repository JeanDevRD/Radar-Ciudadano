(function () {
    'use strict';

    // ---- Modo oscuro de la consola (solo gestores / MAP) ----
    var themeBtn = document.getElementById('themeToggle');
    var rootEl = document.documentElement;

    function syncThemeBtn() {
        if (!themeBtn) { return; }
        var isDark = rootEl.getAttribute('data-console-theme') === 'dark';
        themeBtn.setAttribute('aria-pressed', isDark ? 'true' : 'false');
        themeBtn.title = isDark ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro';
    }

    if (themeBtn) {
        syncThemeBtn();
        themeBtn.addEventListener('click', function () {
            var nextDark = rootEl.getAttribute('data-console-theme') !== 'dark';
            if (nextDark) {
                rootEl.setAttribute('data-bs-theme', 'dark');
                rootEl.setAttribute('data-console-theme', 'dark');
            } else {
                rootEl.removeAttribute('data-bs-theme');
                rootEl.removeAttribute('data-console-theme');
            }
            try { localStorage.setItem('rc_console_theme', nextDark ? 'dark' : 'light'); } catch (e) {}
            syncThemeBtn();
            document.dispatchEvent(new CustomEvent('rc:themechange', { detail: { dark: nextDark } }));
        });
    }

    // ---- Menú lateral en pantallas pequeñas ----
    var sidebar = document.getElementById('consoleSidebar');
    var backdrop = document.getElementById('consoleBackdrop');
    var toggle = document.getElementById('sidebarToggle');

    function setSidebar(open) {
        sidebar.classList.toggle('is-open', open);
        backdrop.classList.toggle('show', open);
        toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
    }

    if (sidebar && backdrop && toggle) {
        toggle.addEventListener('click', function () {
            setSidebar(!sidebar.classList.contains('is-open'));
        });
        backdrop.addEventListener('click', function () { setSidebar(false); });
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') { setSidebar(false); }
        });
    }

    var photoInput = document.querySelector('[data-photo-input]');
    var preview = document.querySelector('[data-photo-preview]');
    var photoError = document.querySelector('[data-photo-error]');

    if (photoInput && preview) {
        var originalPreview = preview.innerHTML;
        var maxBytes = 5242880; // 5 MB, igual que el controlador
        var validExt = /\.(jpe?g|png)$/i;

        photoInput.addEventListener('change', function () {
            var file = photoInput.files[0];
            if (photoError) { photoError.textContent = ''; }

            if (!file) {
                preview.innerHTML = originalPreview;
                return;
            }

            if (!validExt.test(file.name)) {
                photoInput.value = '';
                preview.innerHTML = originalPreview;
                if (photoError) { photoError.textContent = 'Solo se permiten imágenes JPG o PNG.'; }
                return;
            }

            if (file.size > maxBytes) {
                photoInput.value = '';
                preview.innerHTML = originalPreview;
                if (photoError) { photoError.textContent = 'La foto no puede pasar de 5 MB.'; }
                return;
            }

            var img = document.createElement('img');
            img.alt = '';
            img.src = URL.createObjectURL(file);
            preview.innerHTML = '';
            preview.appendChild(img);
        });
    }

    var roleSelect = document.querySelector('[data-role-select]');
    var institutionGroup = document.querySelector('[data-institution-group]');

    if (roleSelect && institutionGroup) {
        var institutionSelect = institutionGroup.querySelector('select');

        var syncInstitution = function () {
            var isMap = roleSelect.value === 'Map';
            institutionGroup.hidden = isMap;
            if (institutionSelect) {
                institutionSelect.required = !isMap;
                if (isMap) { institutionSelect.value = ''; }
            }
        };

        roleSelect.addEventListener('change', syncInstitution);
        syncInstitution();
    }
})();