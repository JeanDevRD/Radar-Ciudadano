using MailKit.Security;
using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.Text.Json;

namespace RadarCiudadano.Infrastructure.Shared.Services.SourceTesters
{
    public class ImapConnectionTester : ConnectionTesterBase
    {
        public ImapConnectionTester(ISecretProtector protector, ILogger<ImapConnectionTester> logger)
            : base(protector, logger)
        {
        }

        public override string Type => nameof(SourceTypes.Email);

        protected override async Task<SourceTestResultDto> ExecuteAsync(JsonElement p, CancellationToken ct)
        {
            var host = Str(p, "host");
            var user = Str(p, "username");
            var password = Secret(p, "password");
            var folder = Str(p, "folder") ?? "INBOX";
            var port = Int(p, "port") ?? 993;
            var useSsl = Bool(p, "useSsl") ?? true;

            if (host is null || user is null || password is null)
            {
                return Fail("Faltan datos de conexión.");
            }

            try
            {
                using var client = new MailKit.Net.Imap.ImapClient { Timeout = 15000 };

                var options = useSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable;
                await client.ConnectAsync(host, port, options, ct);
                await client.AuthenticateAsync(user, password, ct);
                await client.GetFolderAsync(folder, ct);
                await client.DisconnectAsync(true, ct);

                return Ok($"Conexión exitosa. La carpeta \"{folder}\" es accesible.");
            }
            catch (MailKit.Security.AuthenticationException)
            {
                return Fail("Usuario o contraseña incorrectos.");
            }
            catch (MailKit.FolderNotFoundException)
            {
                return Fail("La carpeta indicada no existe en el buzón.");
            }
        }
    }
}