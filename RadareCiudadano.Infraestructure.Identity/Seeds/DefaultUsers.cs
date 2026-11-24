using Microsoft.AspNetCore.Identity;
using RadarCiudadano.Core.Domain.Enums;
using RadarCiudadano.Infraestructure.Identity.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadareCiudadano.Infraestructure.Identity.Seeds
{
    public class DefaultUsers
    {
        public static async Task SeedAsync(UserManager<AppUser> userManager)
        {
            var mapAdminEmail = "admin@map.gob.do";

            var existingUser = await userManager.FindByEmailAsync(mapAdminEmail);
            if (existingUser != null)
            {
                // Si perdió su rol, se lo devuelve.
                if (!await userManager.IsInRoleAsync(existingUser, Role.Map.ToString()))
                {
                    await userManager.AddToRoleAsync(existingUser, Role.Map.ToString());
                }
                return;
            }

            var mapAdmin = new AppUser
            {
                Name = "Administrador",
                LastName = "MAP",
                Email = mapAdminEmail,
                UserName = mapAdminEmail,
                EmailConfirmed = true,
                Status = true,
                InstitucionId = null, // el Administrador General no pertenece a ninguna institución
                
            };

            var result = await userManager.CreateAsync(mapAdmin, "Cambiar123!*");

            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(mapAdmin, Role.Map.ToString());
            }
        }
    }
}
