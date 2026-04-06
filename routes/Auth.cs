using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Data;
namespace ForumAPI;

public record LoginRequest(string Email, string Password);
public record RegisterRequest(string Username, string Email, string Password);
public record LogoutRequest(string refreshToken);
public record RefreshRequest(string refreshToken);
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(WebApplication app)
    {
        app.MapPost("/register", async (RegisterRequest request, ForumDBContext db, TokenService tokenService) =>
        {
            if (await db.Users.AnyAsync(u => u.Username == request.Username))
            {
                return Results.BadRequest("Username already exists");
            }
            if (await db.Users.AnyAsync(u => u.Email == request.Email))        {
                return Results.BadRequest("Email already exists");
            }
            if (!new EmailAddressAttribute().IsValid(request.Email))
            {
                return Results.BadRequest("Invalid email address");
            }
            var user = new User
            {
                Username = request.Username,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                CreatedAt = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return Results.Ok("Registered successfully");
        });
        app.MapPost("/login",async (LoginRequest request, ForumDBContext db, TokenService tokenService) =>
        {
            if (!new EmailAddressAttribute().IsValid(request.Email))
            {
                return Results.BadRequest("Invalid email address");
            }
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return Results.BadRequest("Invalid email or password");
            }
            var token = tokenService.GenerateToken(user);
            var refreshToken = tokenService.GenerateRefreshToken(user);
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);
            await db.SaveChangesAsync();
            return Results.Ok(new { Token = token, RefreshToken = refreshToken });
        });
        app.MapPost("/refresh", async (RefreshRequest request, ForumDBContext db, TokenService tokenService) =>
        {
            var user = await db.Users.FirstOrDefaultAsync(u=>u.RefreshToken == request.refreshToken);
            if(user == null || user.RefreshTokenExpiry < DateTime.UtcNow) {
                return Results.Json(new {message = "Invalid refresh token"}, statusCode:StatusCodes.Status401Unauthorized);
            }
            var token = tokenService.GenerateToken(user);
            var newRefreshToken = tokenService.GenerateRefreshToken(user);
            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);
            await db.SaveChangesAsync();
            return Results.Ok(new { Token = token, RefreshToken = newRefreshToken });
        });
        app.MapPost("/logout", async  (LogoutRequest request, ForumDBContext db) =>
        {
            var user = await db.Users.FirstOrDefaultAsync(u=>u.RefreshToken == request.refreshToken);
            if(user == null || user.RefreshTokenExpiry < DateTime.UtcNow)
            {
                return Results.Json(new {message = "Invalid refresh token"}, statusCode:StatusCodes.Status401Unauthorized);
            }
            user.RefreshToken = null;
            user.RefreshTokenExpiry = null;
            await db.SaveChangesAsync();
            return Results.Ok("Logged out successfully");
        });
    }  

}