using MediatR;
using ProjectReviewScheduling.Application.Common;

namespace ProjectReviewScheduling.Application.Features.Auth.Commands;

public record LoginRequest(string Email, string Password);
public record RegisterRequest(string Email, string Password, string FullName, string Role);
public record AuthResponse(string Token, string UserId, string Email, string FullName, string Role);

public record LoginCommand(string Email, string Password) : IRequest<ApiResponse<AuthResponse>>;
public record RegisterCommand(string Email, string Password, string FullName, string Role) : IRequest<ApiResponse<AuthResponse>>;
