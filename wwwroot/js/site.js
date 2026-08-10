// Colour-scheme toggle. Applies the saved preference before paint where possible,
// falls back to the operating-system setting, and keeps the button's accessible
// state in sync.
(function () {
    'use strict';

    var STORAGE_KEY = 'hr-theme';
    var root = document.documentElement;

    function systemPrefersDark() {
        return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
    }

    function storedTheme() {
        try {
            return window.localStorage.getItem(STORAGE_KEY);
        } catch (e) {
            return null;
        }
    }

    function resolveTheme() {
        return storedTheme() || (systemPrefersDark() ? 'dark' : 'light');
    }

    function applyTheme(theme) {
        root.setAttribute('data-bs-theme', theme);

        var toggle = document.getElementById('themeToggle');
        if (!toggle) {
            return;
        }

        var isDark = theme === 'dark';
        var label = isDark ? 'Switch to light theme' : 'Switch to dark theme';

        toggle.setAttribute('aria-pressed', String(isDark));
        toggle.setAttribute('aria-label', label);
        toggle.setAttribute('title', label);

        var icon = toggle.querySelector('[data-theme-icon]');
        if (icon) {
            icon.textContent = isDark ? '\u2600\uFE0E' : '\u263D\uFE0E';
        }
    }

    applyTheme(resolveTheme());

    document.addEventListener('DOMContentLoaded', function () {
        applyTheme(resolveTheme());

        var toggle = document.getElementById('themeToggle');
        if (!toggle) {
            return;
        }

        toggle.addEventListener('click', function () {
            var next = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
            try {
                window.localStorage.setItem(STORAGE_KEY, next);
            } catch (e) {
                /* Storage unavailable (private mode); the choice simply won't persist. */
            }
            applyTheme(next);
        });
    });
})();
