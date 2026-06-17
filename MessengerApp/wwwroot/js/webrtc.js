// Глобальные переменные
let peerConnection = null;
let localStream = null;
let dotNetRef = null;
let currentCallTargetId = null;
let hubConnection = null;
let screenStream = null;
let remoteAudioStream = null;
let remoteScreenStream = null;
let audioContext = null;
let analyser = null;
let microphoneSource = null;
let isNegotiating = false;
let makingOffer = false;
let ignoreOffer = false;
let currentUserId = null;

// === ИНИЦИАЛИЗАЦИЯ ===
window.initWebRTC = (dotNetObjectReference) => {
    console.log("🔧 WebRTC: DotNet ссылка получена");
    dotNetRef = dotNetObjectReference;
};

// === НАСТРОЙКА PEER CONNECTION ===
function setupPeerConnection(targetUserId) {
    console.log("🔧 Создаём новый PeerConnection");

    peerConnection = new RTCPeerConnection({
        iceServers: [
            { urls: 'stun:stun.l.google.com:19302' },
            { urls: 'stun:stun1.l.google.com:19302' },
            { urls: 'stun:stun2.l.google.com:19302' }
        ]
    });

    // ICE кандидаты
    peerConnection.onicecandidate = (event) => {
        if (event.candidate) {
            console.log("🧊 ICE кандидат сгенерирован");
            try {
                dotNetRef.invokeMethodAsync('OnLocalIceCandidate', targetUserId, JSON.stringify(event.candidate));
            } catch (e) {
                console.error("Ошибка отправки ICE:", e);
            }
        }
    };

    // ✅ ОБРАБОТКА ВХОДЯЩИХ МЕДИА-ПОТОКОВ (КЛЮЧЕВАЯ ФУНКЦИЯ)
    peerConnection.ontrack = (event) => {
        console.log("🔊 ontrack сработал! Тип трека:", event.track.kind);
        console.log("🔊 Streams count:", event.streams.length);

        if (event.track.kind === 'audio') {
            console.log("🎤 Получен АУДИО поток");
            remoteAudioStream = event.streams[0];

            // Ждём появления элемента в DOM
            const attachAudio = () => {
                const remoteAudio = document.getElementById('remoteAudio');
                console.log("🔍 remoteAudio элемент:", remoteAudio);

                if (remoteAudio) {
                    remoteAudio.srcObject = remoteAudioStream;
                    remoteAudio.volume = 1.0;
                    const playPromise = remoteAudio.play();
                    if (playPromise) {
                        playPromise.then(() => {
                            console.log("✅ АУДИО ВОСПРОИЗВОДИТСЯ!");
                        }).catch(e => {
                            console.warn("⚠️ Autoplay заблокирован:", e);
                            // Пробуем ещё раз через 100мс
                            setTimeout(() => {
                                remoteAudio.play().catch(err => console.error("❌ Не удалось воспроизвести:", err));
                            }, 100);
                        });
                    }
                } else {
                    console.warn("⚠️ remoteAudio не найден в DOM, пробуем через 200мс");
                    setTimeout(attachAudio, 200);
                }
            };
            attachAudio();
        }
        else if (event.track.kind === 'video') {
            console.log("📺 Получен ВИДЕО поток (демонстрация)");
            remoteScreenStream = event.streams[0];

            // Уведомляем Blazor, чтобы он показал видео-элемент
            if (dotNetRef) {
                dotNetRef.invokeMethodAsync('OnRemoteScreenShareStarted');
            }

            // Ждём появления элемента в DOM
            const attachVideo = () => {
                const remoteVideo = document.getElementById('remoteScreenVideo');
                console.log("🔍 remoteScreenVideo элемент:", remoteVideo);

                if (remoteVideo) {
                    remoteVideo.srcObject = remoteScreenStream;
                    remoteVideo.play().catch(e => console.warn("⚠️ Video autoplay:", e));
                    console.log("✅ ВИДЕО ПРИВЯЗАНО!");
                } else {
                    console.warn("⚠️ remoteScreenVideo не найден, пробуем через 200мс");
                    setTimeout(attachVideo, 200);
                }
            };
            setTimeout(attachVideo, 300); // Даём время Blazor отрендерить
        }
    };

    // renegotiation при добавлении новых треков (демонстрация экрана)
    peerConnection.onnegotiationneeded = async () => {
        console.log("🔄 negotiationneeded сработал");
        if (isNegotiating || makingOffer) return;

        try {
            isNegotiating = true;
            makingOffer = true;

            const offer = await peerConnection.createOffer();
            await peerConnection.setLocalDescription(offer);

            console.log("📤 Отправляю renegotiation offer");
            await hubConnection.invoke('SendCallOffer', currentCallTargetId, JSON.stringify(offer));
        } catch (err) {
            console.error("❌ Ошибка renegotiation:", err);
        } finally {
            makingOffer = false;
            isNegotiating = false;
        }
    };

    peerConnection.onconnectionstatechange = () => {
        console.log("📞 Состояние соединения:", peerConnection.connectionState);
    };

    peerConnection.oniceconnectionstatechange = () => {
        console.log("🧊 ICE состояние:", peerConnection.iceConnectionState);
    };

    console.log("✅ PeerConnection настроен");
}

// === SIGNALR HUB ===
window.initializeMessengerHub = async (token, dotNetObjectReference, serverBaseUrl, userId) => {
    console.log("🔧 SignalR: Начинаем подключение...");
    console.log("🌐 Server Base URL:", serverBaseUrl);
    console.log("👤 Current User ID:", userId);

    dotNetRef = dotNetObjectReference;
    currentUserId = userId; // ← СОХРАНЯЕМ ID

    let hubUrl = "/hubs/messenger";
    if (serverBaseUrl && serverBaseUrl !== "") {
        const baseUrl = serverBaseUrl.replace(/\/$/, "");
        hubUrl = baseUrl + "/hubs/messenger";
    }

    console.log("🔗 Итоговый URL для SignalR:", hubUrl);

    hubConnection = new signalR.HubConnectionBuilder()
        .withUrl(hubUrl, { accessTokenFactory: () => token })
        .withAutomaticReconnect()
        .build();

    // Подписки на события
    hubConnection.on("OnCallOffer", async (callerId, offerStr) => {
        console.log("📞 Получен Offer от:", callerId);

        if (peerConnection && peerConnection.signalingState !== "closed") {
            console.log("🔄 Это renegotiation");
            try {
                const offer = JSON.parse(offerStr);
                const offerCollision = peerConnection.signalingState === "have-local-offer" ||
                    (makingOffer && peerConnection.signalingState !== "stable");
                ignoreOffer = !callerId && offerCollision;
                if (ignoreOffer) return;

                await peerConnection.setRemoteDescription(new RTCSessionDescription(offer));
                const answer = await peerConnection.createAnswer();
                await peerConnection.setLocalDescription(answer);
                await hubConnection.invoke('SendCallAnswer', callerId, JSON.stringify(answer));
            } catch (err) {
                console.error("❌ Ошибка renegotiation:", err);
            }
        } else {
            dotNetRef.invokeMethodAsync('OnIncomingCallOffer', callerId, offerStr);
        }
    });

    hubConnection.on("OnCallAnswer", async (callerId, answerStr) => {
        console.log("📞 Получен Answer от:", callerId);
        if (!peerConnection) return;

        try {
            const answer = JSON.parse(answerStr);
            if (peerConnection.signalingState === "closed") return;
            await peerConnection.setRemoteDescription(new RTCSessionDescription(answer));
        } catch (err) {
            console.error("❌ Ошибка установки Answer:", err);
        }
    });

    hubConnection.on("OnIceCandidate", async (callerId, candidateStr) => {
        try {
            await window.addRemoteIceCandidate(candidateStr);
        } catch (err) {
            console.error("❌ Ошибка ICE:", err);
        }
    });

    hubConnection.on("OnCallEndedSignal", (userId) => {
        console.log("📴 Звонок завершён");
        dotNetRef.invokeMethodAsync('OnCallEndedSignal', userId);
    });

    hubConnection.on("OnCallRejected", (userId) => {
        console.log("❌ Звонок отклонен");
        dotNetRef.invokeMethodAsync('OnCallRejected', userId);
    });

    hubConnection.on("UserStatusChanged", (userId, isOnline) => {
        dotNetRef.invokeMethodAsync('OnUserStatusChanged', userId, isOnline);
    });

    hubConnection.on("ReceiveMessage", (senderId, senderName, content, time) => {
        dotNetRef.invokeMethodAsync('OnReceiveMessage', senderId, senderName, content, time);
    });

    // ✅ ОБРАБОТКА ПЕРЕПОДКЛЮЧЕНИЯ
    hubConnection.onreconnecting((error) => {
        console.warn("⚠️ SignalR переподключается...", error);
        // Временно ставим офлайн
        if (dotNetRef && currentUserId) {
            dotNetRef.invokeMethodAsync('OnUserStatusChanged', currentUserId, false);
        }
    });

    hubConnection.onreconnected((connectionId) => {
        console.log("✅ SignalR переподключен!", connectionId);
        // Возвращаем онлайн
        if (dotNetRef && currentUserId) {
            dotNetRef.invokeMethodAsync('OnUserStatusChanged', currentUserId, true);
        }
    });

    hubConnection.onclose((error) => {
        console.error("❌ SignalR соединение закрыто:", error);
        // Ставим офлайн
        if (dotNetRef && currentUserId) {
            dotNetRef.invokeMethodAsync('OnUserStatusChanged', currentUserId, false);
        }
    });

    try {
        await hubConnection.start();
        console.log("✅ SignalR подключен к:", hubUrl);
    } catch (err) {
        console.error("❌ Ошибка SignalR:", err);
    }
};

// === НАЧАТЬ ЗВОНОК ===
window.startRealCall = async (targetUserId) => {
    console.log("🚀 startRealCall для:", targetUserId);
    currentCallTargetId = targetUserId;

    try {
        localStream = await navigator.mediaDevices.getUserMedia({
            audio: {
                echoCancellation: true,
                noiseSuppression: true,
                autoGainControl: true
            },
            video: false
        });
        console.log("✅ Микрофон получен:", localStream.getAudioTracks()[0].label);
        window.initMicrophoneAnalyzer();

        setupPeerConnection(targetUserId);

        localStream.getTracks().forEach(track => {
            peerConnection.addTrack(track, localStream);
            console.log("🎵 Трек добавлен:", track.kind);
        });

        const offer = await peerConnection.createOffer();
        await peerConnection.setLocalDescription(offer);
        console.log("✅ Offer создан");

        if (!hubConnection || hubConnection.state !== "Connected") {
            alert("Ошибка: Соединение с сервером потеряно.");
            return false;
        }

        await hubConnection.invoke('SendCallOffer', currentCallTargetId, JSON.stringify(offer));
        console.log("✅ Offer отправлен собеседнику");
        return true;

    } catch (err) {
        console.error("❌ Ошибка startRealCall:", err);
        alert("Ошибка: " + err.message);
        return false;
    }
};

// === ПРИНЯТЬ ЗВОНОК ===
window.answerRealCall = async (callerUserId, offerStr) => {
    console.log("📞 Принимаем звонок от:", callerUserId);
    currentCallTargetId = callerUserId;

    try {
        localStream = await navigator.mediaDevices.getUserMedia({
            audio: {
                echoCancellation: true,
                noiseSuppression: true,
                autoGainControl: true
            },
            video: false
        });
        console.log("✅ Микрофон получен:", localStream.getAudioTracks()[0].label);
        window.initMicrophoneAnalyzer();

        setupPeerConnection(callerUserId);

        localStream.getTracks().forEach(track => {
            peerConnection.addTrack(track, localStream);
        });

        const offer = JSON.parse(offerStr);
        await peerConnection.setRemoteDescription(new RTCSessionDescription(offer));
        console.log("✅ Remote description установлен");

        const answer = await peerConnection.createAnswer();
        await peerConnection.setLocalDescription(answer);
        console.log("✅ Answer создан");

        await hubConnection.invoke('SendCallAnswer', callerUserId, JSON.stringify(answer));
        console.log("✅ Answer отправлен звонящему");
        return true;
    } catch (err) {
        console.error("❌ Ошибка answerRealCall:", err);
        alert("Ошибка приёма звонка: " + err.message);
        return false;
    }
};

// === ICE КАНДИДАТ ===
window.addRemoteIceCandidate = async (candidateStr) => {
    if (!peerConnection) {
        console.warn("⚠️ PeerConnection не создан");
        return;
    }

    try {
        let candidate = typeof candidateStr === 'string' ? JSON.parse(candidateStr) : candidateStr;

        if (!candidate || !candidate.candidate) {
            console.warn("⚠️ Невалидный кандидат");
            return;
        }

        await peerConnection.addIceCandidate(new RTCIceCandidate({
            candidate: candidate.candidate,
            sdpMid: candidate.sdpMid || null,
            sdpMLineIndex: candidate.sdpMLineIndex || null,
            usernameFragment: candidate.usernameFragment
        }));
        console.log("✅ ICE кандидат добавлен");
    } catch (err) {
        if (!ignoreOffer) {
            console.error("❌ Ошибка ICE кандидата:", err);
        }
    }
};

window.sendIceCandidate = async (targetUserId, candidate) => {
    if (hubConnection && hubConnection.state === "Connected") {
        await hubConnection.invoke('SendIceCandidate', targetUserId, candidate);
    }
};

// === ЗАВЕРШИТЬ ЗВОНОК ===
window.endRealCall = async (targetUserId) => {
    console.log("🛑 Завершаем звонок...");
    if (peerConnection) {
        peerConnection.close();
        peerConnection = null;
    }
    if (localStream) {
        localStream.getTracks().forEach(track => track.stop());
        localStream = null;
    }
    if (screenStream) {
        screenStream.getTracks().forEach(track => track.stop());
        screenStream = null;
    }
    if (targetUserId && hubConnection && hubConnection.state === "Connected") {
        await hubConnection.invoke('EndCallSignal', targetUserId);
    }

    const remoteAudio = document.getElementById('remoteAudio');
    if (remoteAudio) remoteAudio.srcObject = null;

    window.cleanupMicrophoneAnalyzer();
    currentCallTargetId = null;
    remoteAudioStream = null;
    remoteScreenStream = null;
    console.log("✅ Звонок завершен");
};

// === ДЕМОМОНСТРАЦИЯ ЭКРАНА ===
window.startScreenShare = async () => {
    console.log("🖥️ Запускаем демонстрацию экрана...");
    try {
        screenStream = await navigator.mediaDevices.getDisplayMedia({
            video: { cursor: "always", frameRate: 30 },
            audio: false
        });

        const screenVideo = document.getElementById('screenShareVideo');
        if (screenVideo) {
            screenVideo.srcObject = screenStream;
        }

        if (peerConnection) {
            screenStream.getVideoTracks().forEach(track => {
                peerConnection.addTrack(track, screenStream);
                console.log("📺 Видео-трек экрана добавлен");
            });
            // onnegotiationneeded автоматически создаст новый offer
        }

        screenStream.getVideoTracks()[0].onended = () => {
            console.log("🛑 Демонстрация остановлена");
            window.stopScreenShare();
            if (dotNetRef) {
                dotNetRef.invokeMethodAsync('OnScreenShareStopped');
            }
        };

        console.log("✅ Демонстрация запущена");
        return true;
    } catch (err) {
        console.error("❌ Ошибка демонстрации:", err);
        return false;
    }
};

window.stopScreenShare = () => {
    console.log("🛑 Останавливаем демонстрацию...");
    if (screenStream) {
        screenStream.getTracks().forEach(track => track.stop());
        screenStream = null;
    }
    const screenVideo = document.getElementById('screenShareVideo');
    if (screenVideo) screenVideo.srcObject = null;
};

// === УПРАВЛЕНИЕ МИКРОФОНОМ ===
window.toggleMicrophone = (isMuted) => {
    if (localStream) {
        localStream.getAudioTracks().forEach(track => {
            track.enabled = !isMuted;
        });
        console.log(`🎤 Микрофон ${isMuted ? 'выключен' : 'включен'}`);
    }
};

// === ОТКЛОНИТЬ ЗВОНОК ===
window.rejectCall = async (callerUserId) => {
    if (hubConnection && hubConnection.state === "Connected") {
        await hubConnection.invoke('RejectCall', callerUserId);
    }
};

// === ПРИВЯЗКА ВИДЕО ===
window.attachRemoteScreenVideo = () => {
    const remoteScreenVideo = document.getElementById('remoteScreenVideo');
    if (remoteScreenVideo && remoteScreenStream) {
        remoteScreenVideo.srcObject = remoteScreenStream;
        remoteScreenVideo.play().catch(e => console.warn("Autoplay:", e));
        console.log("✅ Видео привязано");
    } else {
        console.warn("⚠️ Видео элемент или поток не найдены");
    }
};

// === АНАЛИЗАТОР МИКРОФОНА ===
window.initMicrophoneAnalyzer = () => {
    if (!localStream || audioContext) return;
    try {
        audioContext = new (window.AudioContext || window.webkitAudioContext)();
        analyser = audioContext.createAnalyser();
        analyser.fftSize = 256;
        microphoneSource = audioContext.createMediaStreamSource(localStream);
        microphoneSource.connect(analyser);
        console.log("✅ Анализатор микрофона инициализирован");
    } catch (err) {
        console.error("❌ Ошибка анализатора:", err);
    }
};

window.getMicrophoneLevel = () => {
    if (!analyser) return 0;
    const dataArray = new Uint8Array(analyser.frequencyBinCount);
    analyser.getByteFrequencyData(dataArray);
    const average = dataArray.reduce((a, b) => a + b, 0) / dataArray.length;
    return Math.min(Math.round((average / 128) * 100), 100);
};

window.cleanupMicrophoneAnalyzer = () => {
    if (audioContext) {
        audioContext.close();
        audioContext = null;
        analyser = null;
        microphoneSource = null;
    }
};
// === ТЕСТ ЗВУКА (Запись и воспроизведение) ===
window.testLocalAudio = async (dotNetRef) => {
    console.log("🎤 Начинаем тест звука...");
    try {
        // 1. Запрашиваем микрофон
        const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
        console.log("✅ Микрофон получен для теста");

        // 2. Создаем рекордер
        const mediaRecorder = new MediaRecorder(stream);
        const audioChunks = [];

        mediaRecorder.ondataavailable = event => {
            if (event.data.size > 0) {
                audioChunks.push(event.data);
            }
        };

        mediaRecorder.onstop = () => {
            console.log("⏹️ Запись остановлена, создаем аудио...");
            const audioBlob = new Blob(audioChunks, { type: 'audio/webm' }); // или audio/wav
            const audioUrl = URL.createObjectURL(audioBlob);
            const audio = new Audio(audioUrl);

            // 3. Воспроизводим
            console.log("🔊 Воспроизводим тестовую запись...");
            audio.play().then(() => {
                console.log("✅ Воспроизведение началось!");
                dotNetRef.invokeMethodAsync('OnTestAudioResult', true, "✅ Звук работает! Вы слышите свою запись?");
            }).catch(e => {
                console.error("❌ Ошибка воспроизведения:", e);
                dotNetRef.invokeMethodAsync('OnTestAudioResult', false, "❌ Ошибка динамика: " + e.message);
            });

            // 4. Освобождаем микрофон
            stream.getTracks().forEach(track => track.stop());
        };

        // 5. Запускаем запись на 2 секунды
        console.log("⏺️ Запись 2 секунды... Говорите что-нибудь!");
        dotNetRef.invokeMethodAsync('OnTestAudioResult', null, "⏺️ Запись... Говорите в микрофон (2 сек)");

        mediaRecorder.start();
        setTimeout(() => {
            mediaRecorder.stop();
        }, 2000);

    } catch (err) {
        console.error("❌ Ошибка теста звука:", err);
        dotNetRef.invokeMethodAsync('OnTestAudioResult', false, "❌ Нет доступа к микрофону: " + err.message);
    }
};
// === ПОЛУЧЕНИЕ СПИСКА АУДИО УСТРОЙСТВ ===
window.getAudioDevices = async () => {
    try {
        const devices = await navigator.mediaDevices.enumerateDevices();
        return devices
            .filter(d => d.kind === 'audioinput' || d.kind === 'audiooutput')
            .map(d => ({
                deviceId: d.deviceId,
                label: d.label || `${d.kind} (${d.deviceId.substring(0, 8)}...)`,
                kind: d.kind
            }));
    } catch (err) {
        console.error("Ошибка получения устройств:", err);
        return [];
    }
};

// === ПЕРЕКЛЮЧЕНИЕ МИКРОФОНА ===
window.switchMicrophone = async (deviceId) => {
    try {
        const newStream = await navigator.mediaDevices.getUserMedia({
            audio: { deviceId: { exact: deviceId } }
        });

        // Заменяем аудио-трек в peerConnection
        if (peerConnection && localStream) {
            const audioTrack = newStream.getAudioTracks()[0];
            const sender = peerConnection.getSenders().find(s => s.track?.kind === 'audio');
            if (sender) {
                await sender.replaceTrack(audioTrack);
            }

            // Обновляем локальный стрим
            localStream.getAudioTracks().forEach(t => t.stop());
            localStream = newStream;

            // Пересоздаём анализатор
            window.cleanupMicrophoneAnalyzer();
            window.initMicrophoneAnalyzer();
        }

        console.log("✅ Микрофон переключен");
    } catch (err) {
        console.error("❌ Ошибка переключения микрофона:", err);
    }
};

// === ПЕРЕКЛЮЧЕНИЕ ДИНАМИКОВ ===
window.switchSpeaker = async (deviceId) => {
    const remoteAudio = document.getElementById('remoteAudio');
    if (remoteAudio && remoteAudio.setSinkId) {
        try {
            await remoteAudio.setSinkId(deviceId);
            console.log("✅ Динамики переключены");
        } catch (err) {
            console.error("❌ Ошибка переключения динамиков:", err);
        }
    }
};

// === РЕГУЛИРОВКА ГРОМКОСТИ ===
window.setSpeakerVolume = (volume) => {
    const remoteAudio = document.getElementById('remoteAudio');
    if (remoteAudio) {
        remoteAudio.volume = volume / 100;
    }
};

// === ДЕАФЕН (ВЫКЛЮЧЕНИЕ ЗВУКА) ===
window.toggleDeafen = (isDeafened) => {
    const remoteAudio = document.getElementById('remoteAudio');
    if (remoteAudio) {
        remoteAudio.muted = isDeafened;
    }
};

// === ТЕСТОВЫЙ ЗВУК ===
window.playTestSound = () => {
    const audioContext = new (window.AudioContext || window.webkitAudioContext)();
    const oscillator = audioContext.createOscillator();
    const gainNode = audioContext.createGain();

    oscillator.connect(gainNode);
    gainNode.connect(audioContext.destination);

    oscillator.frequency.value = 440; // A4
    oscillator.type = 'sine';

    gainNode.gain.setValueAtTime(0.3, audioContext.currentTime);
    gainNode.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.5);

    oscillator.start(audioContext.currentTime);
    oscillator.stop(audioContext.currentTime + 0.5);
};
// === ТЕСТ МИКРОФОНА (ЗАПИСЬ И ВОСПРОИЗВЕДЕНИЕ) ===
let mediaRecorder = null;
let audioChunks = [];

window.startMicRecording = async (dotNetRef, seconds) => {
    try {
        const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
        mediaRecorder = new MediaRecorder(stream);
        audioChunks = [];

        mediaRecorder.ondataavailable = (event) => {
            if (event.data.size > 0) audioChunks.push(event.data);
        };

        mediaRecorder.onstop = () => {
            const audioBlob = new Blob(audioChunks, { type: 'audio/webm' });
            const audioUrl = URL.createObjectURL(audioBlob);
            const audio = new Audio(audioUrl);

            audio.play().then(() => {
                dotNetRef.invokeMethodAsync('OnMicTestFinished', true, '✅ Отлично! Вы слышите свою запись?');
            }).catch(() => {
                dotNetRef.invokeMethodAsync('OnMicTestFinished', false, '❌ Ошибка воспроизведения. Проверьте динамики.');
            });

            stream.getTracks().forEach(track => track.stop());
        };

        mediaRecorder.start();
        setTimeout(() => {
            if (mediaRecorder && mediaRecorder.state === 'recording') {
                mediaRecorder.stop();
            }
        }, seconds * 1000);
    } catch (err) {
        dotNetRef.invokeMethodAsync('OnMicTestFinished', false, `❌ Нет доступа к микрофону: ${err.message}`);
    }
};

window.stopMicRecording = () => {
    if (mediaRecorder && mediaRecorder.state === 'recording') {
        mediaRecorder.stop();
    }
};

// === УПРАВЛЕНИЕ ГРОМКОСТЬЮ ===
window.setSpeakerVolume = (volume) => {
    const remoteAudio = document.getElementById('remoteAudio');
    if (remoteAudio) {
        remoteAudio.volume = volume / 100;
    }
};

window.playTestSound = (volume) => {
    const audioContext = new (window.AudioContext || window.webkitAudioContext)();
    const oscillator = audioContext.createOscillator();
    const gainNode = audioContext.createGain();

    oscillator.connect(gainNode);
    gainNode.connect(audioContext.destination);

    oscillator.frequency.value = 440; // Нота Ля (A4)
    oscillator.type = 'sine';

    const vol = (volume || 100) / 100;
    gainNode.gain.setValueAtTime(vol * 0.3, audioContext.currentTime);
    gainNode.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.5);

    oscillator.start(audioContext.currentTime);
    oscillator.stop(audioContext.currentTime + 0.5);
};