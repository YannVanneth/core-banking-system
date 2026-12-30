using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Application.Common.Security;
using CoreBankingSystem.Application.Interfaces;
using CoreBankingSystem.Domain.Entities;
using CoreBankingSystem.Domain.Enums;
using CoreBankingSystem.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoreBankingSystem.Application.Features;

public sealed class AuthService(
    IAppDbContext dbContext,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ICurrentUserService currentUser) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        PasswordPolicy.Validate(request.Password);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (exists)
        {
            throw new DomainException("An account with this email address already exists.");
        }

        var passwordHash = passwordHasher.Hash(request.Password);
        var user = new User(
            email: normalizedEmail,
            fullName: request.FullName,
            passwordHash: passwordHash,
            role: UserRole.Customer);

        var now = DateTimeOffset.UtcNow;
        user.RecordSuccessfulLogin(now);

        var accessToken = tokenService.GenerateAccessToken(user);
        var refreshTokenData = tokenService.GenerateRefreshToken();
        var refreshToken = new RefreshToken(
            userId: user.Id,
            tokenHash: refreshTokenData.TokenHash,
            tokenFamilyId: Guid.CreateVersion7(),
            expiresAt: refreshTokenData.ExpiresAt,
            createdByIp: currentUser.IpAddress,
            userAgent: currentUser.UserAgent);

        await using var dbTransaction = await dbContext.BeginTransactionAsync(cancellationToken);

        dbContext.Users.Add(user);
        dbContext.RefreshTokens.Add(refreshToken);
        AddAuditLog(
            entityId: user.Id,
            action: "UserRegistered",
            performedBy: user.Email,
            details: $"Role={user.Role}");

        await dbContext.SaveChangesAsync(cancellationToken);
        await dbTransaction.CommitAsync(cancellationToken);

        return ToAuthResponse(user, accessToken, refreshTokenData);
    }

    public async Task<UserProfileResponse> CreateStaffUserAsync(
        CreateStaffUserRequest request,
        CancellationToken cancellationToken = default)
    {
        PasswordPolicy.Validate(request.Password);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (exists)
        {
            throw new DomainException("An account with this email address already exists.");
        }

        if (request.CustomerId.HasValue)
        {
            var customerExists = await dbContext.Customers
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.CustomerId.Value, cancellationToken);

            if (!customerExists)
            {
                throw new KeyNotFoundException($"Customer '{request.CustomerId.Value}' was not found.");
            }

            var alreadyLinked = await dbContext.Users
                .AsNoTracking()
                .AnyAsync(u => u.CustomerId == request.CustomerId.Value, cancellationToken);

            if (alreadyLinked)
            {
                throw new DomainException($"Customer '{request.CustomerId.Value}' is already linked to another user.");
            }
        }

        var passwordHash = passwordHasher.Hash(request.Password);
        var user = new User(
            email: normalizedEmail,
            fullName: request.FullName,
            passwordHash: passwordHash,
            role: request.Role,
            customerId: request.CustomerId);

        await using var dbTransaction = await dbContext.BeginTransactionAsync(cancellationToken);

        dbContext.Users.Add(user);
        AddAuditLog(
            entityId: user.Id,
            action: "StaffUserCreated",
            performedBy: currentUser.PerformedBy,
            details: $"Email={user.Email}, Role={user.Role}, CustomerId={user.CustomerId}");

        await dbContext.SaveChangesAsync(cancellationToken);
        await dbTransaction.CommitAsync(cancellationToken);

        return ToProfileResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var now = DateTimeOffset.UtcNow;

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null)
        {
            passwordHasher.VerifyDummy(request.Password);
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            passwordHasher.VerifyDummy(request.Password);
            AddAuditLog(user.Id, "LoginBlockedInactive", user.Email, "Inactive user attempted to sign in.");
            await dbContext.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (user.IsLockedOut(now))
        {
            AddAuditLog(user.Id, "LoginBlockedLockedOut", user.Email, $"LockedUntil={user.LockoutEnd:O}");
            await dbContext.SaveChangesAsync(cancellationToken);
            throw new AccountLockedException(user.LockoutEnd!.Value);
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            var lockedOut = user.RecordFailedLogin(now);
            AddAuditLog(
                entityId: user.Id,
                action: lockedOut ? "AccountLocked" : "LoginFailed",
                performedBy: user.Email,
                details: lockedOut
                    ? $"FailedAttempts={user.FailedLoginAttempts}, LockedUntil={user.LockoutEnd:O}"
                    : $"FailedAttempts={user.FailedLoginAttempts}");

            await dbContext.SaveChangesAsync(cancellationToken);

            if (lockedOut)
            {
                throw new AccountLockedException(user.LockoutEnd!.Value);
            }

            throw new UnauthorizedException("Invalid email or password.");
        }

        user.RecordSuccessfulLogin(now);

        var accessToken = tokenService.GenerateAccessToken(user);
        var refreshTokenData = tokenService.GenerateRefreshToken();
        var refreshToken = new RefreshToken(
            userId: user.Id,
            tokenHash: refreshTokenData.TokenHash,
            tokenFamilyId: Guid.CreateVersion7(),
            expiresAt: refreshTokenData.ExpiresAt,
            createdByIp: currentUser.IpAddress,
            userAgent: currentUser.UserAgent);

        await using var dbTransaction = await dbContext.BeginTransactionAsync(cancellationToken);

        dbContext.RefreshTokens.Add(refreshToken);
        AddAuditLog(
            entityId: user.Id,
            action: "LoginSucceeded",
            performedBy: user.Email,
            details: $"Role={user.Role}, TokenFamilyId={refreshToken.TokenFamilyId}");

        await dbContext.SaveChangesAsync(cancellationToken);
        await dbTransaction.CommitAsync(cancellationToken);

        return ToAuthResponse(user, accessToken, refreshTokenData);
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = tokenService.HashRefreshToken(request.RefreshToken.Trim());
        var now = DateTimeOffset.UtcNow;

        var storedToken = await dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        if (storedToken.IsRevoked)
        {
            await RevokeTokenFamilyAsync(
                storedToken.UserId,
                storedToken.TokenFamilyId,
                now,
                "Refresh token reuse detected",
                cancellationToken);

            AddAuditLog(
                entityId: storedToken.UserId,
                action: "RefreshTokenReuseDetected",
                performedBy: storedToken.User.Email,
                details: $"TokenFamilyId={storedToken.TokenFamilyId}, ReusedTokenId={storedToken.Id}");

            await dbContext.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Refresh token reuse detected. Session has been revoked.");
        }

        if (storedToken.IsExpired(now))
        {
            throw new UnauthorizedException("Refresh token has expired.");
        }

        var user = storedToken.User;
        if (!user.IsActive || user.IsLockedOut(now))
        {
            storedToken.Revoke(now, "User account is inactive or locked");
            await dbContext.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("User account is not permitted to sign in.");
        }

        var accessToken = tokenService.GenerateAccessToken(user);
        var nextRefreshTokenData = tokenService.GenerateRefreshToken();
        var nextRefreshToken = new RefreshToken(
            userId: user.Id,
            tokenHash: nextRefreshTokenData.TokenHash,
            tokenFamilyId: storedToken.TokenFamilyId,
            expiresAt: nextRefreshTokenData.ExpiresAt,
            createdByIp: currentUser.IpAddress,
            userAgent: currentUser.UserAgent);

        await using var dbTransaction = await dbContext.BeginTransactionAsync(cancellationToken);

        storedToken.Revoke(now, "Rotated", nextRefreshTokenData.TokenHash);
        dbContext.RefreshTokens.Add(nextRefreshToken);
        AddAuditLog(
            entityId: user.Id,
            action: "TokenRefreshed",
            performedBy: user.Email,
            details: $"TokenFamilyId={storedToken.TokenFamilyId}");

        await dbContext.SaveChangesAsync(cancellationToken);
        await dbTransaction.CommitAsync(cancellationToken);

        return ToAuthResponse(user, accessToken, nextRefreshTokenData);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedException("Authentication is required.");

        var now = DateTimeOffset.UtcNow;

        if (request.RevokeAllSessions)
        {
            var activeTokens = await dbContext.RefreshTokens
                .Where(rt => rt.UserId == userId && rt.RevokedAt == null && rt.ExpiresAt > now)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.Revoke(now, "User logged out of all sessions");
            }

            AddAuditLog(userId, "LoggedOutAllSessions", currentUser.PerformedBy, $"RevokedCount={activeTokens.Count}");
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new DomainException("Either refreshToken must be provided or revokeAllSessions must be true.");
        }

        var tokenHash = tokenService.HashRefreshToken(request.RefreshToken.Trim());
        var storedToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && rt.UserId == userId, cancellationToken);

        if (storedToken is null)
        {
            return;
        }

        await RevokeTokenFamilyAsync(userId, storedToken.TokenFamilyId, now, "User logged out", cancellationToken);
        AddAuditLog(userId, "LoggedOut", currentUser.PerformedBy, $"TokenFamilyId={storedToken.TokenFamilyId}");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedException("Authentication is required.");

        PasswordPolicy.Validate(request.NewPassword);

        if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
        {
            throw new DomainException("New password must be different from the current password.");
        }

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User '{userId}' was not found.");

        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new UnauthorizedException("Current password is incorrect.");
        }

        var now = DateTimeOffset.UtcNow;

        await using var dbTransaction = await dbContext.BeginTransactionAsync(cancellationToken);

        user.ChangePassword(passwordHasher.Hash(request.NewPassword));

        var activeTokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAt == null && rt.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.Revoke(now, "Password changed");
        }

        AddAuditLog(
            entityId: user.Id,
            action: "PasswordChanged",
            performedBy: user.Email,
            details: $"RevokedSessions={activeTokens.Count}");

        await dbContext.SaveChangesAsync(cancellationToken);
        await dbTransaction.CommitAsync(cancellationToken);
    }

    public async Task<UserProfileResponse> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedException("Authentication is required.");

        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User '{userId}' was not found.");

        return ToProfileResponse(user);
    }

    private async Task RevokeTokenFamilyAsync(
        Guid userId,
        Guid tokenFamilyId,
        DateTimeOffset now,
        string reason,
        CancellationToken cancellationToken)
    {
        var familyTokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.TokenFamilyId == tokenFamilyId && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in familyTokens)
        {
            token.Revoke(now, reason);
        }
    }

    private void AddAuditLog(Guid entityId, string action, string performedBy, string? details)
    {
        dbContext.AuditLogs.Add(new AuditLog(
            entityName: nameof(User),
            entityId: entityId,
            action: action,
            performedBy: performedBy,
            details: details,
            ipAddress: currentUser.IpAddress));
    }

    private static UserProfileResponse ToProfileResponse(User user) => new(
        user.Id,
        user.Email,
        user.FullName,
        user.Role,
        user.CustomerId,
        user.IsActive,
        user.LastLoginAt,
        user.CreatedAt);

    private static AuthResponse ToAuthResponse(
        User user,
        GeneratedAccessToken accessToken,
        GeneratedRefreshToken refreshToken) => new(
        accessToken.Token,
        accessToken.ExpiresAt,
        refreshToken.RawToken,
        refreshToken.ExpiresAt,
        "Bearer",
        ToProfileResponse(user));
}
