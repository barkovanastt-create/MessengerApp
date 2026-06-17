using MessengerApp.Api.DTOs;
using MessengerApp.Models;
using MessengerApp.Shared.DTOs;
using Microsoft.JSInterop;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace MessengerApp.Services;

public class ApiService
{
    private readonly HttpClient _http;
    private readonly IJSRuntime _js;

    public ApiService(HttpClient http, IJSRuntime js)
    {
        _http = http;
        _js = js;
    }

    // ===== TOKEN MANAGEMENT =====

    public async Task SetTokenAsync(string token)
    {
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        await _js.InvokeVoidAsync("localStorage.setItem", "token", token);
    }

    public async Task LoadTokenAsync()
    {
        var token = await _js.InvokeAsync<string>("localStorage.getItem", "token");
        if (!string.IsNullOrEmpty(token))
        {
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }
    }

    public async Task LogoutAsync()
    {
        _http.DefaultRequestHeaders.Authorization = null;
        await _js.InvokeVoidAsync("localStorage.removeItem", "token");
    }

    // ===== AUTH =====

    public async Task<CheckEmailResponse?> CheckEmailAsync(string email)
    {
        try
        {
            Console.WriteLine($"🔵 [CheckEmail] START: {email}");
            Console.WriteLine($"🔵 [CheckEmail] BaseAddress: {_http.BaseAddress}");

            var request = new CheckEmailRequest(email);
            var response = await _http.PostAsJsonAsync("api/auth/check-email", request);

            var content = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"🔵 [CheckEmail] Status: {response.StatusCode}");
            Console.WriteLine($"🔵 [CheckEmail] Body: {content}");

            if (response.IsSuccessStatusCode)
            {
                var result = System.Text.Json.JsonSerializer.Deserialize<CheckEmailResponse>(
                    content,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                Console.WriteLine($"🔵 [CheckEmail] Result: Exists={result?.Exists}");
                return result;
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔴 [CheckEmail] EXCEPTION: {ex.GetType().Name}");
            Console.WriteLine($"🔴 [CheckEmail] Message: {ex.Message}");
            if (ex.InnerException != null)
                Console.WriteLine($"🔴 [CheckEmail] Inner: {ex.InnerException.Message}");
            return null;
        }
    }

    public async Task<UsernameCheckResult?> CheckUsernameAsync(string username)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/check-username", new { username });
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<UsernameCheckResult>();
            }
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"CheckUsername error: {ex.Message}");
            return null;
        }
    }

    public async Task<(VerifyCodeResponse? Result, string? Error)> VerifyCodeAsync(string email, string code)
    {
        try
        {
            var request = new VerifyCodeRequest(email, code);
            var response = await _http.PostAsJsonAsync("api/auth/verify-code", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<VerifyCodeResponse>();
                if (result?.Success == true && result.Token != null)
                {
                    await SetTokenAsync(result.Token);
                }
                return (result, null);
            }
            return (null, "Ошибка подтверждения");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"VerifyCode error: {ex.Message}");
            return (null, "Ошибка соединения с сервером");
        }
    }

    public async Task<(AuthResponse? Result, string? Error)> LoginAsync(string email, string password)
    {
        try
        {
            Console.WriteLine($"🔵 [Login] START: {email}");

            var request = new LoginRequest(email, password);
            var response = await _http.PostAsJsonAsync("api/auth/login", request);

            var content = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"🔵 [Login] Status: {response.StatusCode}");
            Console.WriteLine($"🔵 [Login] Body: {content}");

            if (response.IsSuccessStatusCode)
            {
                var result = System.Text.Json.JsonSerializer.Deserialize<AuthResponse>(
                    content,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (result?.Token != null)
                {
                    await SetTokenAsync(result.Token);
                }
                Console.WriteLine($"🔵 [Login] Success: Token={result?.Token != null}");
                return (result, null);
            }
            else
            {
                try
                {
                    var errorObj = System.Text.Json.JsonSerializer.Deserialize<ErrorDto>(
                        content,
                        new System.Text.Json.JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });
                    return (null, errorObj?.Error ?? "Неверный email или пароль");
                }
                catch
                {
                    return (null, content);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔴 [Login] EXCEPTION: {ex.GetType().Name}: {ex.Message}");
            return (null, $"Ошибка соединения: {ex.Message}");
        }
    }

    public async Task<(AuthResponse? Result, string? Error)> RegisterAsync(
        string email, string displayName, string username, string password)
    {
        try
        {
            Console.WriteLine($"🔵 [Register] START: {email}, {username}");

            var request = new RegisterRequest(email, displayName, username, password);
            var response = await _http.PostAsJsonAsync("api/auth/register", request);

            var content = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"🔵 [Register] Status: {response.StatusCode}");
            Console.WriteLine($"🔵 [Register] Body: {content}");

            if (response.IsSuccessStatusCode)
            {
                var result = System.Text.Json.JsonSerializer.Deserialize<AuthResponse>(
                    content,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                return (result, null);
            }
            else
            {
                try
                {
                    var errorObj = System.Text.Json.JsonSerializer.Deserialize<RegisterErrorDto>(
                        content,
                        new System.Text.Json.JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });
                    if (errorObj?.Errors != null && errorObj.Errors.Any())
                        return (null, string.Join(", ", errorObj.Errors));
                    return (null, errorObj?.Error ?? errorObj?.Message ?? "Ошибка регистрации");
                }
                catch
                {
                    return (null, content);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔴 [Register] EXCEPTION: {ex.GetType().Name}: {ex.Message}");
            return (null, $"Ошибка соединения: {ex.Message}");
        }
    }

    public async Task<(VerifyCodeResponse? Result, string? Error)> VerifyEmailAsync(string email, string code)
    {
        try
        {
            var request = new VerifyCodeRequest(email, code);
            var response = await _http.PostAsJsonAsync("api/auth/verify-email", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<VerifyCodeResponse>();
                return (result, null);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                try
                {
                    var errorObj = await response.Content.ReadFromJsonAsync<ErrorDto>();
                    return (null, errorObj?.Error ?? "Ошибка подтверждения");
                }
                catch
                {
                    return (null, errorContent);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"VerifyEmail error: {ex.Message}");
            return (null, "Ошибка соединения с сервером");
        }
    }

    public async Task<(bool Success, string? Error)> ResendConfirmationAsync(string email)
    {
        try
        {
            var request = new CheckEmailRequest(email);
            var response = await _http.PostAsJsonAsync("api/auth/resend-confirmation", request);
            return (response.IsSuccessStatusCode, null);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ResendConfirmation error: {ex.Message}");
            return (false, "Ошибка соединения с сервером");
        }
    }

    // ===== SERVERS =====

    public async Task<List<ServerDto>?> GetMyServersAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<ServerDto>>("api/servers");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetServers error: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> DeleteServerAsync(int serverId)
    {
        try
        {
            var response = await _http.DeleteAsync($"api/servers/{serverId}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DeleteServer error: {ex.Message}");
            return false;
        }
    }

    // ===== CHANNELS =====

    public async Task<List<ChannelDto>?> GetServerChannelsAsync(int serverId)
    {
        try
        {
            return await _http.GetFromJsonAsync<List<ChannelDto>>($"api/channels/server/{serverId}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetChannels error: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> DeleteChannelAsync(int channelId)
    {
        try
        {
            var response = await _http.DeleteAsync($"api/channels/{channelId}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DeleteChannel error: {ex.Message}");
            return false;
        }
    }

    // ===== FOLDERS =====

    public async Task<List<FolderDto>?> GetServerFoldersAsync(int serverId)
    {
        try
        {
            return await _http.GetFromJsonAsync<List<FolderDto>>($"api/folders/server/{serverId}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetFolders error: {ex.Message}");
            return null;
        }
    }

    // ===== MESSAGES =====

    public async Task<List<MessageDto>?> GetChannelMessagesAsync(int channelId, int limit = 50)
    {
        try
        {
            return await _http.GetFromJsonAsync<List<MessageDto>>($"api/messages/channel/{channelId}?limit={limit}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetMessages error: {ex.Message}");
            return null;
        }
    }

    public async Task<MessageDto?> SendMessageAsync(string content, int channelId, int? replyToId = null)
    {
        try
        {
            var request = new SendMessageRequest(content, replyToId);
            var response = await _http.PostAsJsonAsync($"api/messages?channelId={channelId}", request);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<MessageDto>();
            }
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SendMessage error: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> DeleteMessageAsync(int messageId)
    {
        try
        {
            var response = await _http.DeleteAsync($"api/messages/{messageId}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DeleteMessage error: {ex.Message}");
            return false;
        }
    }

    // ===== CHATS =====

    public async Task<List<ChatDto>?> GetChatsAsync()
    {
        try
        {
            Console.WriteLine($"🔵 [GetChats] BaseAddress: {_http.BaseAddress}");

            var response = await _http.GetAsync("api/chats");
            var content = await response.Content.ReadAsStringAsync();

            Console.WriteLine($"🔵 [GetChats] Status: {response.StatusCode}");
            Console.WriteLine($"🔵 [GetChats] Body: {content}");

            if (!response.IsSuccessStatusCode) return null;

            var chats = new List<ChatDto>();

            using var doc = System.Text.Json.JsonDocument.Parse(content);
            foreach (var element in doc.RootElement.EnumerateArray())
            {
                var chat = new ChatDto
                {
                    Type = element.GetProperty("type").GetString() ?? "",
                    Id = element.GetProperty("id").ToString(),
                    Name = element.GetProperty("name").GetString() ?? "",
                    LastMessage = element.TryGetProperty("lastMessage", out var lm) ? lm.GetString() : null,
                    UnreadCount = element.TryGetProperty("unreadCount", out var uc) ? uc.GetInt32() : 0
                };

                if (element.TryGetProperty("lastMessageTime", out var lmt) && lmt.ValueKind != System.Text.Json.JsonValueKind.Null)
                {
                    chat.LastMessageTime = lmt.GetDateTime();
                }

                if (element.TryGetProperty("abbreviation", out var abbr))
                {
                    chat.Abbreviation = abbr.GetString();
                }

                chats.Add(chat);
            }

            Console.WriteLine($"🔵 [GetChats] Parsed {chats.Count} chats");
            return chats;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔴 [GetChats] Exception: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    public async Task<CurrentUserDto?> GetCurrentUserAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<CurrentUserDto>("api/auth/me");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetCurrentUser error: {ex.Message}");
            return null;
        }
    }

    public record CurrentUserDto(string Id, string Email, string DisplayName, string Username);

    public async Task<List<DirectMessageDto>?> GetDirectMessagesAsync(string otherUserId, int limit = 50)
    {
        try
        {
            return await _http.GetFromJsonAsync<List<DirectMessageDto>>($"api/chats/direct/{otherUserId}?limit={limit}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetDirectMessages error: {ex.Message}");
            return null;
        }
    }

    public async Task<DirectMessageDto?> SendDirectMessageAsync(string receiverId, string content)
    {
        try
        {
            var request = new { receiverId, content };
            var response = await _http.PostAsJsonAsync("api/chats/direct", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DirectMessageDto>();
                return result;
            }
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SendDirectMessage error: {ex.Message}");
            return null;
        }
    }

    public async Task MarkAsReadAsync(string otherUserId)
    {
        try
        {
            await _http.PostAsync($"api/chats/direct/{otherUserId}/read", null);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"MarkAsRead error: {ex.Message}");
        }
    }

    // ===== CONTACTS =====

    public async Task<List<ContactDto>?> GetContactsAsync(string? status = null)
    {
        try
        {
            var url = "api/contacts";
            if (status != null) url += $"?status={status}";

            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;

            var content = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"🔵 [GetContacts] Status: {response.StatusCode}");
            Console.WriteLine($"🔵 [GetContacts] Body: {content}");

            var options = new System.Text.Json.JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return System.Text.Json.JsonSerializer.Deserialize<List<ContactDto>>(content, options);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔴 [GetContacts] Exception: {ex.Message}");
            return null;
        }
    }

    public async Task<(bool Success, string? Error)> AddContactAsync(string usernameOrEmail)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/contacts", new { usernameOrEmail });

            if (response.IsSuccessStatusCode)
            {
                return (true, null);
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            try
            {
                var errorObj = await response.Content.ReadFromJsonAsync<ErrorDto>();
                return (false, errorObj?.Error ?? "Ошибка");
            }
            catch
            {
                return (false, errorContent);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"AddContact error: {ex.Message}");
            return (false, "Ошибка соединения");
        }
    }

    public async Task<bool> UpdateContactStatusAsync(int contactId, string status)
    {
        try
        {
            var response = await _http.PutAsJsonAsync($"api/contacts/{contactId}/status", new { status });
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"UpdateContactStatus error: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> DeleteContactAsync(int contactId)
    {
        try
        {
            var response = await _http.DeleteAsync($"api/contacts/{contactId}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DeleteContact error: {ex.Message}");
            return false;
        }
    }

    public async Task<IEnumerable<UserSearchResult>?> SearchUsersAsync(string query)
    {
        try
        {
            var response = await _http.GetAsync($"api/users/search?query={Uri.EscapeDataString(query)}");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<IEnumerable<UserSearchResult>>();
            }
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SearchUsers error: {ex.Message}");
            return null;
        }
    }

    public async Task<(bool Success, string? Error)> AddContactByUserIdAsync(string userId)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/users/contacts/by-id", new { userId });

            if (response.IsSuccessStatusCode)
            {
                return (true, null);
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            try
            {
                var errorObj = await response.Content.ReadFromJsonAsync<ErrorDto>();
                return (false, errorObj?.Error ?? "Ошибка добавления контакта");
            }
            catch
            {
                return (false, errorContent);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"AddContactByUserId error: {ex.Message}");
            return (false, "Ошибка соединения с сервером");
        }
    }

    public async Task<bool> EditDirectMessageAsync(int messageId, string newContent)
    {
        try
        {
            var response = await _http.PutAsJsonAsync($"api/chats/direct/message/{messageId}",
                new { content = newContent });
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> DeleteDirectMessageAsync(int messageId)
    {
        try
        {
            var response = await _http.DeleteAsync($"api/chats/direct/message/{messageId}");
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    // ===== VOICE / CALLS =====

    public async Task JoinVoiceChannelAsync(int channelId)
    {
        try
        {
            await _js.InvokeVoidAsync("joinVoiceChannel", channelId);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"JoinVoice error: {ex.Message}");
        }
    }

    public async Task LeaveVoiceChannelAsync(int channelId)
    {
        try
        {
            await _js.InvokeVoidAsync("leaveVoiceChannel", channelId);
        }
        catch { }
    }

    public async Task ToggleMuteAsync(int channelId, bool isMuted)
    {
        try
        {
            await _js.InvokeVoidAsync("toggleMute", channelId, isMuted);
        }
        catch { }
    }

    public async Task StartScreenShareAsync(int channelId)
    {
        try
        {
            await _js.InvokeVoidAsync("startScreenShare", channelId);
        }
        catch { }
    }

    public async Task StopScreenShareAsync(int channelId)
    {
        try
        {
            await _js.InvokeVoidAsync("stopScreenShare", channelId);
        }
        catch { }
    }

    public async Task SendVoiceChatMessageAsync(int channelId, string message)
    {
        try
        {
            await _js.InvokeVoidAsync("sendVoiceChatMessage", channelId, message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SendVoiceChatMessage error: {ex.Message}");
        }
    }

    // === ПРЯМЫЕ ЗВОНКИ 1-НА-1 ===
    public string GetServerBaseUrl()
    {
        return _http.BaseAddress?.ToString().TrimEnd('/') ?? "";
    }
    public async Task StartDirectCallAsync(string targetUserId, bool withVideo)
    {
        try
        {
            await _js.InvokeVoidAsync("startDirectCall", targetUserId, withVideo); // ← ИСПРАВЛЕНО: было JSRuntime
        }
        catch (Exception ex)
        {
            Console.WriteLine($"StartDirectCall error: {ex.Message}");
        }
    }

    public async Task AcceptCallAsync(string callerConnectionId)
    {
        try
        {
            await _js.InvokeVoidAsync("acceptCall", callerConnectionId);
        }
        catch { }
    }

    public async Task RejectCallAsync(string callerConnectionId)
    {
        try
        {
            await _js.InvokeVoidAsync("rejectCall", callerConnectionId);
        }
        catch { }
    }

    public async Task EndCallAsync(string targetUserId)
    {
        try
        {
            await _js.InvokeVoidAsync("endCall", targetUserId);
        }
        catch { }
    }
    public async Task<List<ServerDto>> GetServersAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<ServerDto>>("api/servers") ?? new();
        }
        catch { return new(); }
    }

    public async Task<ServerDto?> CreateServerAsync(string name)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/servers", new { name });
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<ServerDto>();
        }
        catch { }
        return null;
    }

    public async Task<ServerDto?> GetServerAsync(int serverId)
    {
        try
        {
            return await _http.GetFromJsonAsync<ServerDto>($"api/servers/{serverId}");
        }
        catch { return null; }
    }

    // Каналы
    public async Task<ChannelDto?> CreateChannelAsync(int serverId, string name, string type, int? folderId = null)
    {
        try
        {
            var response = await _http.PostAsJsonAsync($"api/servers/{serverId}/channels", new { name, type, folderId });
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<ChannelDto>();
        }
        catch { }
        return null;
    }

    public async Task<List<ServerMessageDto>> GetChannelMessagesAsync(int channelId)
    {
        try
        {
            return await _http.GetFromJsonAsync<List<ServerMessageDto>>($"api/channels/{channelId}/messages") ?? new();
        }
        catch { return new(); }
    }

    public async Task<ServerMessageDto?> SendMessageAsync(int channelId, string content)
    {
        try
        {
            var response = await _http.PostAsJsonAsync($"api/channels/{channelId}/messages", new { content });
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<ServerMessageDto>();
        }
        catch { }
        return null;
    }

    // Папки
    public async Task<FolderDto?> CreateFolderAsync(int serverId, string name)
    {
        try
        {
            var response = await _http.PostAsJsonAsync($"api/servers/{serverId}/folders", new { name });
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<FolderDto>();
        }
        catch { }
        return null;
    }

    // Роли
    public async Task<List<RoleDto>> GetServerRolesAsync(int serverId)
    {
        try
        {
            return await _http.GetFromJsonAsync<List<RoleDto>>($"api/servers/{serverId}/roles") ?? new();
        }
        catch { return new(); }
    }

    // Участники
    public async Task<List<MemberDto>> GetServerMembersAsync(int serverId)
    {
        try
        {
            return await _http.GetFromJsonAsync<List<MemberDto>>($"api/servers/{serverId}/members") ?? new();
        }
        catch { return new(); }
    }

    public record UserSearchResult(string Id, string DisplayName, string Username, string Email, bool IsAlreadyContact);
}

// DTO для личных сообщений
public record DirectMessageDto
{
    public int Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? EditedAt { get; set; }
    public bool IsRead { get; set; }
    public bool IsDeleted { get; set; } = false;

    // Конструктор для удобства
    public DirectMessageDto(int id, string content, string authorId, string authorName, DateTime createdAt, bool isRead)
    {
        Id = id;
        Content = content;
        AuthorId = authorId;
        AuthorName = authorName;
        CreatedAt = createdAt;
        IsRead = isRead;
    }
} // ← ДОБАВЛЕНА ЗАКРЫВАЮЩАЯ СКОБКА

public record ContactDto(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("displayName")] string DisplayName,
    [property: JsonPropertyName("username")] string Username,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("createdAt")] DateTime CreatedAt,
    [property: JsonPropertyName("isIncoming")] bool IsIncoming = false,
    [property: JsonPropertyName("isOutgoing")] bool IsOutgoing = false,
    [property: JsonPropertyName("isOnline")] bool IsOnline = false // ← ДОБАВЬ ЭТУ СТРОКУ
);

// ===== DTO для клиентских ответов =====
public record UsernameCheckResult(bool Available, string? Message);

// Внутренние DTO для парсинга ошибок
internal record ErrorDto(string? Error);
internal record RegisterErrorDto(List<string>? Errors, string? Message, string? Error);