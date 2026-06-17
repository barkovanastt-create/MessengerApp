let connection;

window.initializeNotifications = async (token, dotNetRef) => {
    connection = new signalR.HubConnectionBuilder()
        .withUrl("/callHub", { accessTokenFactory: () => token })   // ← Изменили на CallHub
        .withAutomaticReconnect()
        .build();

    // === CALL EVENTS (Звонки 1-на-1) ===
    connection.on("IncomingCall", (callerId, callerName, withVideo, connectionId) => {
        console.log(`📞 Входящий звонок от ${callerName}`);
        dotNetRef.invokeMethodAsync("OnIncomingCall", callerId, callerName, withVideo, connectionId);
    });

    connection.on("CallAccepted", (userId) => {
        console.log(`✅ Звонок принят ${userId}`);
        dotNetRef.invokeMethodAsync("OnCallAccepted", userId);
    });

    connection.on("CallRejected", () => {
        console.log(`❌ Звонок отклонён`);
        dotNetRef.invokeMethodAsync("OnCallRejected");
    });

    connection.on("CallEnded", (userId) => {
        console.log(`📴 Звонок завершён`);
        dotNetRef.invokeMethodAsync("OnCallEnded", userId);
    });

    try {
        await connection.start();
        console.log("✅ CallHub подключён успешно");
    } catch (err) {
        console.error("❌ CallHub connection error:", err);
    }

    // Глобальные функции для звонков
    window.startDirectCall = (targetUserId, withVideo) => connection.invoke("StartCall", targetUserId, withVideo);
    window.acceptCall = (callerConnectionId) => connection.invoke("AcceptCall", callerConnectionId);
    window.rejectCall = (callerConnectionId) => connection.invoke("RejectCall", callerConnectionId);
    window.endCall = (targetUserId) => connection.invoke("EndCall", targetUserId);
};

window.stopNotifications = async () => {
    if (connection) await connection.stop();
};
// === WebRTC для активных звонков ===
let localStream = null;

window.initializeCall = async (isVideo) => {
    try {
        const constraints = {
            audio: true,
            video: isVideo
        };

        localStream = await navigator.mediaDevices.getUserMedia(constraints);

        // Показываем своё видео в углу
        if (isVideo) {
            const localVideo = document.getElementById('localVideo');
            if (localVideo) {
                localVideo.srcObject = localStream;
            }
        }

        console.log("✅ Media stream получен");
    } catch (err) {
        console.error("❌ Ошибка доступа к микрофону/камере:", err);
    }
};

window.endCallWebRTC = async () => {
    if (localStream) {
        localStream.getTracks().forEach(track => track.stop());
        localStream = null;
    }
    console.log("✅ Звонок завершён, медиа освобождено");
};

window.toggleMicrophone = (isMuted) => {
    if (localStream) {
        localStream.getAudioTracks().forEach(track => {
            track.enabled = !isMuted;
        });
    }
};

window.toggleCamera = (isOff) => {
    if (localStream) {
        localStream.getVideoTracks().forEach(track => {
            track.enabled = !isOff;
        });
    }
};
let hubConnection;

window.initializeMessengerHub = async (token, dotNetRef) => {
    hubConnection = new signalR.HubConnectionBuilder()
        .withUrl("/messengerHub", { accessTokenFactory: () => token })
        .withAutomaticReconnect()
        .build();

    hubConnection.on("UserStatusChanged", (userId, isOnline) => {
        dotNetRef.invokeMethodAsync("OnUserStatusChanged", userId, isOnline);
    });

    hubConnection.on("ReceiveMessage", (senderId, senderName, content, timeStr) => {
        // Преобразуем строку времени в Date, если нужно, или передаем как есть
        dotNetRef.invokeMethodAsync("OnReceiveMessage", senderId, senderName, content, timeStr);
    });

    hubConnection.on("OnCallOffer", (callerId, offer) => {
        dotNetRef.invokeMethodAsync("OnIncomingCallOffer", callerId, offer);
    });

    hubConnection.on("OnCallAnswer", async (callerId, answer) => {
        // Этот вызов обрабатывается внутри JS startRealCall, но можно продублировать
    });

    hubConnection.on("OnIceCandidate", (callerId, candidate) => {
        dotNetRef.invokeMethodAsync("OnRemoteIceCandidate", candidate);
    });

    hubConnection.on("OnCallEndedSignal", (userId) => {
        dotNetRef.invokeMethodAsync("OnCallEndedSignal", userId);
    });

    try {
        await hubConnection.start();
        console.log("✅ MessengerHub подключен");
    } catch (err) {
        console.error("❌ Ошибка подключения к MessengerHub:", err);
    }
};