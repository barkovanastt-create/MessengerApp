// Прокрутка чата вниз (плавно)
window.scrollToBottom = function () {
    const messagesArea = document.getElementById('messages-area');
    if (messagesArea) {
        messagesArea.scrollTo({
            top: messagesArea.scrollHeight,
            behavior: 'smooth'
        });
    }
};

// Прокрутка вниз мгновенно
window.scrollToBottomInstant = function () {
    const messagesArea = document.getElementById('messages-area');
    if (messagesArea) {
        messagesArea.scrollTop = messagesArea.scrollHeight;
    }
};

// Прокрутка текстового канала
window.scrollToBottomTextChannel = function () {
    const messagesArea = document.getElementById('text-messages-area');
    if (messagesArea) {
        messagesArea.scrollTo({
            top: messagesArea.scrollHeight,
            behavior: 'smooth'
        });
    }
};