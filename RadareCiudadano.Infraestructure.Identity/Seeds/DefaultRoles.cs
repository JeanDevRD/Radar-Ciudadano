using RadarCiudadano.Core.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using System.Data;

namespace RadarCiudadano.Infraestructure.Identity.Seeds
{
    public static class DefaultRoles
    {
        public async static Task SeedAsync(RoleManager<IdentityRole> roleManager)
        {
            await roleManager.CreateAsync(new IdentityRole(Role.Administrator.ToString()));
            await roleManager.CreateAsync(new IdentityRole(Role.Manager.ToString()));
            await roleManager.CreateAsync(new IdentityRole(Role.Map.ToString()));

        }
    }
}
