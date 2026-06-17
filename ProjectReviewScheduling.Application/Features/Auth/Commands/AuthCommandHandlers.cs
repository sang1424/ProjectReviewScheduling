using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectReviewScheduling.Application.Common;
using ProjectReviewScheduling.Application.Common.Interfaces;
using ProjectReviewScheduling.Domain.Entities;
using ProjectReviewScheduling.Domain.Enums;

namespace ProjectReviewScheduling.Application.Features.Auth.Commands;

public class LoginCommandHandler : IRequestHandler<LoginCommand, ApiResponse<AuthResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;

    public LoginCommandHandler(UserManager<ApplicationUser> userManager, IJwtService jwtService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
    }

    public async Task<ApiResponse<AuthResponse>> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return ApiResponse<AuthResponse>.Fail("Invalid email or password.");

        var validPassword = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!validPassword)
            return ApiResponse<AuthResponse>.Fail("Invalid email or password.");

        var token = _jwtService.GenerateToken(user.Id, user.Email!, user.FullName, user.Role.ToString());

        return ApiResponse<AuthResponse>.Ok(
            new AuthResponse(token, user.Id, user.Email!, user.FullName, user.Role.ToString()),
            "Login successful.");
    }
}

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, ApiResponse<AuthResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;

    public RegisterCommandHandler(UserManager<ApplicationUser> userManager, IJwtService jwtService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
    }

    public async Task<ApiResponse<AuthResponse>> Handle(RegisterCommand request, CancellationToken ct)
    {
        if (!Enum.TryParse<UserRole>(request.Role, true, out var role))
            return ApiResponse<AuthResponse>.Fail("Invalid role. Must be Moderator, Lecturer, or Student.");

        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            return ApiResponse<AuthResponse>.Fail("Email is already registered.");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            Role = role
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return ApiResponse<AuthResponse>.Fail("Registration failed.", result.Errors.Select(e => e.Description).ToList());

        await _userManager.AddToRoleAsync(user, role.ToString());

        var token = _jwtService.GenerateToken(user.Id, user.Email!, user.FullName, role.ToString());

        return ApiResponse<AuthResponse>.Ok(
            new AuthResponse(token, user.Id, user.Email!, user.FullName, role.ToString()),
            "Registration successful.");
    }
}
