using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;
using RadarCiudadano.Core.Application.DTOs.Ingestion;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services.Ingestion;
using RadarCiudadano.Core.Domain.Common.Enums;

namespace RadarCiudadano.Infrastructure.Shared.Services.Ingestion
{
    // 4.2: correos no leídos -> reportes. Message-ID = ExternalId. Se marcan como leídos DESPUÉS de crear los reportes.
    public class ImapSourceReader : ISourceReader
    {
        private const int MaxMessagesPerRun = 50;

        private readonly ISecretProtector _protector;
        private readonly ILogger<ImapSourceReader> _logger;

        public ImapSourceReader(ISecretProtector protector, ILogger<ImapSourceReader> logger)
        {
            _protector = protector;
            _logger = logger;
        }

        public string Type => nameof(SourceTypes.Email);

        public async Task<IReadOnlyList<IngestItem>> FetchAsync(SourceReadRequest request, CancellationToken ct)
        {
            var p = SourceParameters.Parse(request.ParametersJson, _protector);
            var (client, folder) = await OpenAsync(p, FolderAccess.ReadOnly, ct);

            using (client)
            {
                var uids = await folder.SearchAsync(SearchQuery.NotSeen, ct);
                var host = p.Str("host") ?? "imap";
                var user = p.Str("username") ?? string.Empty;
                var items = new List<IngestItem>();

                foreach (var uid in uids.Take(MaxMessagesPerRun))
                {
                    // Carpeta en solo lectura y MailKit usa BODY.PEEK: leer no marca el correo como leído.
                    var message = await folder.GetMessageAsync(uid, ct);
                    items.Add(ToItem(message, uid, folder.UidValidity, host, user));
                }

                await client.DisconnectAsync(true, ct);
                return items;
            }
        }

        public async Task AcknowledgeAsync(SourceReadRequest request, IReadOnlyList<IngestItem> processed, CancellationToken ct)
        {
            var tokens = processed
                .Select(i => i.AckToken?.Split(':'))
                .Where(t => t is { Length: 2 } && uint.TryParse(t[0], out _) && uint.TryParse(t[1], out _))
                .Select(t => (Validity: uint.Parse(t![0]), Uid: uint.Parse(t[1])))
                .ToList();

            if (tokens.Count == 0)
            {
                return;
            }

            var p = SourceParameters.Parse(request.ParametersJson, _protector);
            var (client, folder) = await OpenAsync(p, FolderAccess.ReadWrite, ct);

            using (client)
            {
                // Si el buzón se reconstruyó (UidValidity distinto) los UID viejos ya no valen.
                var uids = tokens
                    .Where(t => t.Validity == folder.UidValidity)
                    .Select(t => new UniqueId(t.Uid))
                    .ToList();

                if (uids.Count > 0)
                {
                    await folder.AddFlagsAsync(uids, MessageFlags.Seen, true, ct);
                }

                await client.DisconnectAsync(true, ct);
            }
        }

        private static async Task<(ImapClient Client, IMailFolder Folder)> OpenAsync(
            SourceParameters p, FolderAccess access, CancellationToken ct)
        {
            var host = p.Str("host");
            var user = p.Str("username");
            var password = p.Secret("password");

            if (host is null || user is null || password is null)
            {
                throw new InvalidOperationException("Faltan datos de conexión IMAP.");
            }

            var port = p.Int("port") ?? 993;
            var useSsl = p.Bool("useSsl") ?? true;
            var folderName = p.Str("folder") ?? "INBOX";

            var client = new ImapClient { Timeout = 20_000 };

            try
            {
                await client.ConnectAsync(host, port,
                    useSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, ct);
                await client.AuthenticateAsync(user, password, ct);

                var folder = await client.GetFolderAsync(folderName, ct);
                await folder.OpenAsync(access, ct);

                return (client, folder);
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }

        private static IngestItem ToItem(MimeMessage message, UniqueId uid, uint uidValidity, string host, string ownUser)
        {
            var from = message.From.Mailboxes.FirstOrDefault()?.Address;

            var externalId = !string.IsNullOrWhiteSpace(message.MessageId)
                ? message.MessageId
                : $"imap:{host}:{uidValidity}:{uid.Id}";

            var body = !string.IsNullOrWhiteSpace(message.TextBody)
                ? message.TextBody
                : HtmlText.ToPlain(message.HtmlBody);

            var ignore = IsAutomatic(message, from, ownUser);

            // El remitente solo se guarda como correo de contacto (para avisarle de los avances), nunca su nombre.
            return new IngestItem(
                ExternalId: externalId,
                Subject: message.Subject,
                Comment: body.Trim(),
                SourceUrl: null,
                ContactEmail: ignore ? null : from,
                AckToken: $"{uidValidity}:{uid.Id}",
                Ignore: ignore);
        }

        // Evita bucles: el sistema responde con "Hemos recibido tu reporte" al remitente; si ese remitente
        // fuera otro robot, se contestarían entre sí.
        private static bool IsAutomatic(MimeMessage message, string? from, string ownUser)
        {
            var autoSubmitted = message.Headers["Auto-Submitted"];
            if (!string.IsNullOrWhiteSpace(autoSubmitted)
                && !autoSubmitted.Trim().Equals("no", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var precedence = message.Headers["Precedence"]?.ToLowerInvariant();
            if (precedence is not null && (precedence.Contains("bulk") || precedence.Contains("junk") || precedence.Contains("list")))
            {
                return true;
            }

            if (message.Headers.Contains("List-Id") || string.IsNullOrWhiteSpace(from))
            {
                return true;
            }

            var address = from.ToLowerInvariant();
            return address.Contains("mailer-daemon")
                   || address.Contains("postmaster")
                   || address.Contains("no-reply")
                   || address.Contains("noreply")
                   || address.Equals(ownUser.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
