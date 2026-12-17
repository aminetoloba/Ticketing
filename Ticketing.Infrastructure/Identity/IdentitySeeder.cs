using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Ticketing.Application.Common;

namespace Ticketing.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedRolesAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        // Participant -> User : on renomme le rôle, les utilisateurs suivent (lien par id)
        var participant = await roleManager.FindByNameAsync("Participant");
        if (participant is not null && !await roleManager.RoleExistsAsync(Roles.User))
        {
            participant.Name = Roles.User;
            await roleManager.UpdateAsync(participant);
        }

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var created = await roleManager.CreateAsync(
                    new IdentityRole<Guid> { Id = Guid.NewGuid(), Name = role });
                if (!created.Succeeded)
                    throw new InvalidOperationException(
                        $"Création du rôle {role} impossible : "
                        + string.Join(" ", created.Errors.Select(e => e.Description)));
            }
        }

        // Organizer -> User : on bascule les utilisateurs puis on supprime l'ancien rôle
        var organizer = await roleManager.FindByNameAsync("Organizer");
        if (organizer is not null)
        {
            foreach (var user in await userManager.GetUsersInRoleAsync("Organizer"))
            {
                if (!await userManager.IsInRoleAsync(user, Roles.User))
                    await userManager.AddToRoleAsync(user, Roles.User);
                await userManager.RemoveFromRoleAsync(user, "Organizer");
            }
            await roleManager.DeleteAsync(organizer);
        }
    }

    public static async Task SeedSuperAdminAsync(
        IServiceProvider services, string? email, string? password, string? fullName)
    {
        // Sans configuration, on ne crée rien
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                FullName = string.IsNullOrWhiteSpace(fullName) ? "Super Admin" : fullName
            };

            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
                throw new InvalidOperationException(
                    "Seed du super admin impossible : "
                    + string.Join(" ", created.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(user, Roles.SuperAdmin))
            await userManager.AddToRoleAsync(user, Roles.SuperAdmin);
    }
}
