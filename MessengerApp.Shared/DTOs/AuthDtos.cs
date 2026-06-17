namespace MessengerApp.Shared.DTOs;

// ===== AUTH =====
public record LoginRequest(string Email, string Password);
public record RegisterRequest(string Email, string DisplayName, string Username, string Password);
public record AuthResponse(string? Token, string? Email, string? Username, string? DisplayName);
public record CheckEmailRequest(string Email);
public record CheckEmailResponse(bool Exists);
public record VerifyCodeRequest(string Email, string Code);
public record VerifyCodeResponse(bool Success, string? Token);
