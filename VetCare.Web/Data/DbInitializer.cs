using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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

        foreach (var role in new[] { AppRoles.Admin, AppRoles.Veterinarian, AppRoles.Member })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        const string adminEmail = "b241210048@sakarya.edu.tr";
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, FullName = "Ömer Hamza Elmas", EmailConfirmed = true };
            if ((await userManager.CreateAsync(admin, "sau")).Succeeded)
                await userManager.AddToRoleAsync(admin, AppRoles.Admin);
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

            var s1 = new ClinicService { Name = "Genel Muayene", Description = "Detaylı fiziksel kontrol", DurationMinutes = 30, Price = 750, ClinicId = clinic.Id };
            var s2 = new ClinicService { Name = "Karma Aşı", Description = "Yıllık koruyucu aşı", DurationMinutes = 20, Price = 950, ClinicId = clinic.Id };
            var s3 = new ClinicService { Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği", DurationMinutes = 45, Price = 1800, ClinicId = clinic.Id };
            context.ClinicServices.AddRange(s1, s2, s3);
            await context.SaveChangesAsync();

            var vetUser = new ApplicationUser { UserName = "dr.ayse@vetcare.com", Email = "dr.ayse@vetcare.com", FullName = "Dr. Ayşe Yılmaz", EmailConfirmed = true };
            if ((await userManager.CreateAsync(vetUser, "sau")).Succeeded)
            {
                await userManager.AddToRoleAsync(vetUser, AppRoles.Veterinarian);
                var vet = new Veterinarian { FullName = "Dr. Ayşe Yılmaz", Specialization = "Dahiliye ve Aşı Uzmanı", Phone = "0555 111 22 33", UserId = vetUser.Id, ClinicId = clinic.Id };
                context.Veterinarians.Add(vet);
                await context.SaveChangesAsync();

                context.VeterinarianServices.AddRange(
                    new VeterinarianService { VeterinarianId = vet.Id, ClinicServiceId = s1.Id },
                    new VeterinarianService { VeterinarianId = vet.Id, ClinicServiceId = s2.Id },
                    new VeterinarianService { VeterinarianId = vet.Id, ClinicServiceId = s3.Id }
                );

                foreach (DayOfWeek day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
                {
                    context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                    {
                        VeterinarianId = vet.Id,
                        DayOfWeek = day,
                        StartTime = new TimeSpan(9, 0, 0),
                        EndTime = new TimeSpan(18, 0, 0)
                    });
                }
                await context.SaveChangesAsync();
            }

            var memberUser = new ApplicationUser { UserName = "uye@vetcare.com", Email = "uye@vetcare.com", FullName = "Can Demir", EmailConfirmed = true };
            if ((await userManager.CreateAsync(memberUser, "sau")).Succeeded)
            {
                await userManager.AddToRoleAsync(memberUser, AppRoles.Member);
                var pet = new Pet
                {
                    Name = "Pamuk",
                    Species = "Kedi",
                    Breed = "Tekir",
                    BirthDate = DateTime.SpecifyKind(new DateTime(2023, 5, 10), DateTimeKind.Utc),
                    WeightKg = 4.2,
                    OwnerId = memberUser.Id
                };
                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                context.VaccinationRecords.AddRange(
                    new VaccinationRecord { PetId = pet.Id, VaccineName = "İç-Dış Parazit", AdministeredDate = DateTime.UtcNow.AddMonths(-2), NextDueDate = DateTime.UtcNow.AddMonths(1), Notes = "Sorunsuz uygulandı" },
                    new VaccinationRecord { PetId = pet.Id, VaccineName = "Kuduz Aşısı", AdministeredDate = DateTime.UtcNow.AddMonths(-6), NextDueDate = DateTime.UtcNow.AddMonths(6), Notes = "Yıllık tekrar" }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}
