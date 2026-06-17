// Инициализация полей кода
window.initCodeInputs = function () {
    const inputs = document.querySelectorAll('.code-input');
    inputs.forEach(input => {
        input.value = '';
        input.classList.remove('filled');
    });

    // Фокус на первое поле
    if (inputs.length > 0) {
        setTimeout(() => {
            inputs[0].focus();
        }, 50);
    }
};

// Фокус на конкретное поле
window.focusCodeInput = function (inputId) {
    const input = document.getElementById(inputId);
    if (input) {
        input.focus();
        input.select();
    }
};

// Получить весь код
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
};

// Обновить визуальное состояние поля
function updateFieldState(input) {
    if (input.value.length > 0) {
        input.classList.add('filled');
    } else {
        input.classList.remove('filled');
    }
}

// Переход на следующее поле
function moveToNext(currentInput) {
    const next = currentInput.nextElementSibling;
    if (next && next.classList.contains('code-input')) {
        next.focus();
        next.select();
    }
}

// Переход на предыдущее поле
function moveToPrev(currentInput) {
    const prev = currentInput.previousElementSibling;
    if (prev && prev.classList.contains('code-input')) {
        prev.focus();
        prev.select();
    }
}

// Обработка ввода — только цифры, автопереход
document.addEventListener('input', function (e) {
    if (!e.target.classList.contains('code-input')) return;

    const input = e.target;
    const value = input.value;

    // Оставляем только последнюю цифру
    const digit = value.replace(/\D/g, '').slice(-1);
    input.value = digit;

    updateFieldState(input);

    // Если ввели цифру — переходим дальше
    if (digit) {
        moveToNext(input);
    }
});

// Обработка клавиш
document.addEventListener('keydown', function (e) {
    if (!e.target.classList.contains('code-input')) return;

    const input = e.target;

    if (e.key === 'Backspace') {
        if (input.value === '') {
            // Пустое поле — переход назад
            moveToPrev(input);
            // Очищаем предыдущее
            if (document.activeElement && document.activeElement.classList.contains('code-input')) {
                document.activeElement.value = '';
                updateFieldState(document.activeElement);
            }
        } else {
            input.value = '';
            updateFieldState(input);
        }
        e.preventDefault();
    }

    if (e.key === 'ArrowLeft') {
        moveToPrev(input);
        e.preventDefault();
    }

    if (e.key === 'ArrowRight') {
        moveToNext(input);
        e.preventDefault();
    }
});

// Обработка вставки
document.addEventListener('paste', function (e) {
    if (!e.target.classList.contains('code-input')) return;

    e.preventDefault();

    const pastedText = (e.clipboardData || window.clipboardData).getData('text');
    const digits = pastedText.replace(/\D/g, '').slice(0, 6);

    const container = e.target.parentElement;
    const inputs = container.querySelectorAll('.code-input');

    for (let i = 0; i < inputs.length && i < digits.length; i++) {
        inputs[i].value = digits[i];
        updateFieldState(inputs[i]);
    }

    // Фокус на следующее пустое или последнее
    const focusIndex = Math.min(digits.length, inputs.length - 1);
    inputs[focusIndex].focus();
    inputs[focusIndex].select();
});

// Запрет ввода не-цифр через keydown (до того как символ появится)
document.addEventListener('keydown', function (e) {
    if (!e.target.classList.contains('code-input')) return;

    const input = e.target;

    // Разрешаем: цифры, Backspace, Delete, Tab, стрелки, Ctrl+A/C/V/X
    if (e.key.length === 1 && !/\d/.test(e.key) &&
        !e.ctrlKey && !e.metaKey) {
        e.preventDefault();
    }
});