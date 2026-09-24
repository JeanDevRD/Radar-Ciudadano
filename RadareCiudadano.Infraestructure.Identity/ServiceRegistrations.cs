using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RadarCiudadano.Infraestructure.Identity.Context;
using RadarCiudadano.Infraestructure.Identity.Entities;
using RadarCiudadano.Infraestructure.Identity.Seeds;


namespace RadareCiudadano.Infraestructure.Identity
{
    public static class ServiceRegistrations
    {
        // Único método de registro: la WebApp de la consola interna solo usa
        // cookies (Módulo 7). No hay JWT porque la Web API es pública y
        // anónima (crear reporte, consultar por código, listar instituciones):
        // no necesita autenticar a nadie, así que no hace falta el esquema
        // dual Cookie + JwtBearer que sí necesitan proyectos con API interna.
        public static void AddIdentityLayer(this IServiceCollection services, IConfiguration config)
        {
            #region Context
            // Misma base de datos que RadarCiudadanoContext (DefaultConnection);
            // IdentityContext ya la separa con su propio esquema ("Identity").
            var connectionString = config.GetConnectionString("DefaultConnection");

            services.AddDbContext<IdentityContext>(opt =>
            {
                opt.UseNpgsql(connectionString,
                    m => m.MigrationsAssembly(typeof(IdentityContext).Assembly.FullName));
            });
            #endregion

            #region Identity
            services.Configure<IdentityOptions>(opt =>
            {
                // Contraseña (Módulo 7: mínimo 8, mayúscula, número y carácter especial)
                opt.Password.RequiredLength = 8;
                opt.Password.RequireUppercase = true;
                opt.Password.RequireLowercase = true;
                opt.Password.RequireDigit = true;
                opt.Password.RequireNonAlphanumeric = true;

                // Bloqueo por intentos fallidos (Módulo 7: 5 intentos, 10 minutos)
                opt.Lockout.MaxFailedAccessAttempts = 5;
                opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
                opt.Lockout.AllowedForNewUsers = true;

                opt.User.RequireUniqueEmail = true;

                // No se usa el flujo de confirmación de correo de Identity:
                // la cuenta se activa con el enlace que envía INotificationService

                opt.SignIn.RequireConfirmedAccount = false;
            });

            services.AddIdentity<AppUser, IdentityRole>()
                .AddEntityFrameworkStores<IdentityContext>()
                .AddDefaultTokenProviders(); // ya incluye el DataProtectorTokenProvider por defecto

            // Vida del token de activación de cuenta y de restablecimiento de
            // contraseña: 12 horas (Módulo 7).
            services.Configure<DataProtectionTokenProviderOptions>(opt =>
            {
                opt.TokenLifespan = TimeSpan.FromHours(12);
            });

            services.ConfigureApplicationCookie(opt =>
            {
                opt.LoginPath = "/Account/Login";
                opt.LogoutPath = "/Account/Logout";
                opt.AccessDeniedPath = "/Account/AccessDenied";

                opt.Cookie.HttpOnly = true;
                opt.Cookie.SameSite = SameSiteMode.Lax;
                opt.Cookie.SecurePolicy = CookieSecurePolicy.Always;

                opt.ExpireTimeSpan = TimeSpan.FromMinutes(180);
                opt.SlidingExpiration = true;
            });
            #endregion
        }

        // Se llama una sola vez al iniciar la app (ver Program.cs más abajo).
        public static async Task RunIdentitySeedAsync(this IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var services = scope.ServiceProvider;

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<AppUser>>();

            // Clase ya existente en el proyecto (Seeds/DefaultRoles.cs).
            // OJO: la clase se llama "DefaulRoles" (sin la segunda "t") — es un
            // typo que ya está en el repo; lo dejo igual para que compile, pero
            // vale la pena renombrarla cuando la toquen.
            await DefaulRoles.SeedAsync(roleManager);

            // TODO (F0.8, Persona 2): seed del Admin MAP y el Admin ITLA.
            // await DefaultUsers.SeedAsync(userManager);
        }
    }
}
