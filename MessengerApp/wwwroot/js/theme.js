// Применение темы при загрузке (до рендера Blazor)
(function () {
    const saved = localStorage.getItem('theme');

    if (saved === 'light') {
        document.body.classList.add('light-theme');
    } else if (saved === 'auto') {
        const isDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
        if (!isDark) {
            document.body.classList.add('light-theme');
        }
    }
})();

// Слушатель изменения системной темы
window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', function (e) {
    const saved = localStorage.getItem('theme');
    if (saved === 'auto') {
        if (e.matches) {
            document.body.classList.remove('light-theme');
        } else {
            document.body.classList.add('light-theme');
        }
    }
});