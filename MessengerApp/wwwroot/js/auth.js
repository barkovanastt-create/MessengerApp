// Инициализация полей кода
window.initCodeInputs = function () {
    const inputs = document.querySelectorAll('.code-input');
    inputs.forEach(input => {
        input.value = '';
        input.classList.remove('filled');
    });

    if (inputs.length > 0) {
        setTimeout(() => {
            inputs[0].focus();
        }, 100);
    }
};

// Получить код из всех полей
window.getCodeValue = function () {
    const inputs = document.querySelectorAll('.code-input');
    let code = '';
    inputs.forEach(input => {
        code += input.value;
    });
    return code;
};

// Очистить все поля
window.clearCodeInputs = function () {
    const inputs = document.querySelectorAll('.code-input');
    inputs.forEach(input => {
        input.value = '';
        input.classList.remove('filled');
    });

    if (inputs.length > 0) {
        inputs[0].focus();
    }
};

// Сфокусироваться на поле
window.focusCodeInput = function (inputId) {
    const input = document.getElementById(inputId);
    if (input) {
        input.focus();
        input.select();
    }
};

// Обработка ввода в поля кода
document.addEventListener('input', function (e) {
    if (e.target.classList.contains('code-input')) {
        const input = e.target;
        const value = input.value;

        // Оставляем только цифры
        const digit = value.replace(/\D/g, '').slice(-1);
        input.value = digit;

        if (digit) {
            input.classList.add('filled');

            // Переход на следующее поле
            const next = input.nextElementSibling;
            if (next && next.classList.contains('code-input')) {
                next.focus();
                next.select();
            }
        } else {
            input.classList.remove('filled');
        }
    }
});

// Обработка Backspace
document.addEventListener('keydown', function (e) {
    if (e.target.classList.contains('code-input')) {
        const input = e.target;

        if (e.key === 'Backspace') {
            if (!input.value) {
                const prev = input.previousElementSibling;
                if (prev && prev.classList.contains('code-input')) {
                    prev.focus();
                    prev.select();
                }
            }
        }
    }
});