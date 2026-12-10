using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetCare.Web.Constants;
using VetCare.Web.Models.Entities;

namespace VetCare.Web.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles = [AppRoles.Admin, AppRoles.Veterinarian, AppRoles.Member];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        const string adminEmail = "b241210048@sakarya.edu.tr";
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Ömer Hamza Elmas",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, "sau");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
            }
        }

        if (!await context.Clinics.AnyAsync())
        {
            var clinic = new Clinic
            {
                Name = "VetCare Merkez Veteriner Kliniği",
                Address = "Serdivan, Sakarya",
                Phone = "0264 555 01 01",
                OpeningTime = new TimeSpan(9, 0, 0),
                ClosingTime = new TimeSpan(19, 0, 0)
            };

            context.Clinics.Add(clinic);
            await context.SaveChangesAsync();

            context.ClinicServices.AddRange(
                new ClinicService { Name = "Genel Muayene", Description = "Detaylı fiziksel kontrol", DurationMinutes = 30, Price = 750, ClinicId = clinic.Id },
                new ClinicService { Name = "Karma Aşı", Description = "Yıllık koruyucu aşı uygulaması", DurationMinutes = 20, Price = 950, ClinicId = clinic.Id },
                new ClinicService { Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği", DurationMinutes = 45, Price = 1800, ClinicId = clinic.Id },
                new ClinicService { Name = "Tıraş ve Bakım", Description = "Tüy bakımı ve tırnak kesimi", DurationMinutes = 60, Price = 1100, ClinicId = clinic.Id }
            );

            await context.SaveChangesAsync();
        }
    }
}
