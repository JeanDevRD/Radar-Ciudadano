using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Infraestructure.Identity.Context;
using RadarCiudadano.Infraestructure.Identity.Entities;
using RadarCiudadano.Infraestructure.Identity.Seeds;
using RadarCiudadano.Infraestructure.Identity.Services;
using RadareCiudadano.Infraestructure.Identity.Seeds;


namespace RadareCiudadano.Infraestructure.Identity
{
    public static class ServiceRegistrations
    {
        // Único método de registro: la WebApp de la consola interna solo usa
        // cookies (Módulo 7). No hay JWT porque la Web API es pública y
        // anónima (crear reporte, consultar por código, listar instituciones):
        // no necesita autenticar a nadie, así que no hace falta el esquema
        // dual Cookie + JwtBearer que sí necesitan proyectos con API interna.
        // Único método de registro: la WebApp de la consola interna solo usa
        // cookies (Módulo 7). No hay JWT porque la Web API es pública y
        // anónima (crear reporte, consultar por código, listar instituciones):
        // no necesita autenticar a nadie.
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

                // No se activa el gate nativo de Identity: el chequeo de
                // "cuenta activada" (EmailConfirmed) ya lo hace a mano
                // AccountServiceForApp.AuthenticateAsync antes de firmar in.
                opt.SignIn.RequireConfirmedAccount = false;
            });

            services.AddIdentity<AppUser, IdentityRole>()
                .AddEntityFrameworkStores<IdentityContext>()
                .AddDefaultTokenProviders(); // ya incluye el DataProtectorTokenProvider por defecto

            // Vida del token de activación de cuenta y de restablecimiento de
            // contraseña: 12 horas (Módulo 7). Es el mismo token para ambos
            // flujos (ver BaseAccountService.ResetPasswordAsync).
            services.Configure<DataProtectionTokenProviderOptions>(opt =>
            {
                opt.TokenLifespan = TimeSpan.FromHours(12);
            });

            services.ConfigureApplicationCookie(opt =>
            {
                // OJO: inferido de las rutas ya hardcodeadas en
                // BaseAccountService.cs ("Login/ResetPassword",
                // "Login/ConfirmEmail"), que asumen un controlador llamado
                // "Login", no "Account". Confirma que sea así en tu WebApp;
                // si tu controlador se llama distinto, ajusta estas 3 líneas
                // Y las rutas dentro de BaseAccountService.cs para que coincidan.
                opt.LoginPath = "/Login/Index";
                opt.LogoutPath = "/Login/Logout";
                opt.AccessDeniedPath = "/Login/AccessDenied";

                opt.Cookie.HttpOnly = true;
                opt.Cookie.SameSite = SameSiteMode.Lax;
                opt.Cookie.SecurePolicy = CookieSecurePolicy.Always;

                opt.ExpireTimeSpan = TimeSpan.FromMinutes(180);
                opt.SlidingExpiration = true;
            });
            #endregion

            #region Services
            services.AddScoped<IAccountServiceForWebApp, AccountServiceForApp>();

            services.AddHttpContextAccessor();
            #endregion
        }

        // Se llama una sola vez al iniciar la app (ver Program.cs).
        public static async Task RunIdentitySeedAsync(this IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var services = scope.ServiceProvider;

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<AppUser>>();
            // ServiceRegistrations.RunIdentitySeedAsync
            var config = services.GetRequiredService<IConfiguration>();

            // OJO: la clase se llama "DefaulRoles" (sin la segunda "t") — typo
            // ya existente en el repo; se deja igual para que compile.
            await DefaultRoles.SeedAsync(roleManager);
            await DefaultUsers.SeedAsync(userManager, config);
        }
    }
}
