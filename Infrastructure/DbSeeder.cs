using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebApi.Auth;
using WebApi.Models;

namespace WebApi.Infrastructure;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        foreach (var name in new[] { Roles.Admin, Roles.Customer })
            if (!await db.Roles.AnyAsync(r => r.NameRole == name))
                db.Roles.Add(new Role { NameRole = name });
        await db.SaveChangesAsync();

        var admin = configuration.GetSection("Seed:Admin");
        var (username, email, password) = (admin["Username"], admin["Email"], admin["Password"]);
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        if (await db.Users.AnyAsync(u => u.Username == username || u.Email == email))
            return;

        var user = new User
        {
            Username = username,
            Email = email,
            Role = await db.Roles.FirstAsync(r => r.NameRole == Roles.Admin),
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        user.PasswordHash = hasher.HashPassword(user, password);

        db.Users.Add(user);
        await db.SaveChangesAsync();
    }
}
