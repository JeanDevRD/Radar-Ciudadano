using RadarCiudadano.Core.Application.DTOs.Dashboard;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    // Consultas en vivo: cada indicador es una agregación en SQL (GROUP BY), no se cargan los reportes en memoria.
    // Las únicas lecturas "crudas" son 2-3 columnas para promediar tiempos y el campo Keywords.
    public class DashboardService : IDashboardService
    {
        private const int TopItems = 10;
        private const int KeywordLimit = 40;
        private const int MaxKeywordRows = 5000;

        // A DEBATIR (documento, Módulo 6): umbral de alerta = crecimiento >= 30% frente a la semana anterior,
        // con al menos 5 reportes esta semana y presencia en 2 o más instituciones.
        private const double AlertGrowth = 0.30;
        private const int AlertMinCount = 5;
        private const int AlertMinInstitutions = 2;
        private const int MaxAlertRows = 20000;

        private static readonly string Resolved = nameof(ReportStatus.Resolved);
        private static readonly string Closed = nameof(ReportStatus.Closed);

        private static readonly string[] Months = ["ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic"];

        private readonly IReportRepository _reports;
        private readonly IInstitutionRepository _institutions;

        public DashboardService(IReportRepository reports, IInstitutionRepository institutions)
        {
            _reports = reports;
            _institutions = institutions;
        }

        // ------------------------------------------------------------------ Institucional

        public Task<InstitutionalDashboardDto> GetInstitutionalAsync(DashboardFilterDto filter)
        {
            if (filter.InstitutionId is not int institutionId)
            {
                throw new ArgumentException("El dashboard institucional requiere una institución.", nameof(filter));
            }

            var query = Scoped(filter, institutionId);

            var dto = new InstitutionalDashboardDto
            {
                Total = query.Count(),
                ByCategory = TopByName(query, "Sin categoría"),
                ByArea = ByArea(query),
                BySource = BySource(query),
                ByPriority = Fixed(
                    query.GroupBy(r => r!.Priority).Select(g => new { g.Key, Count = g.Count() }).ToList()
                         .Select(x => (x.Key, x.Count)).ToList(),
                    ReportLabels.PriorityOptions, "Sin clasificar"),
                BySentiment = Fixed(
                    query.GroupBy(r => r!.Sentiment).Select(g => new { g.Key, Count = g.Count() }).ToList()
                         .Select(x => (x.Key, x.Count)).ToList(),
                    ReportLabels.SentimentOptions, "Sin clasificar"),
                Trend = Trend(institutionId),
                Sla = Sla(query),
                Keywords = Keywords(query),
                Heatmap = Heatmap(query)
            };

            return Task.FromResult(dto);
        }

        // ---------------------------------------------------------------------- Nacional

        public async Task<NationalDashboardDto> GetNationalAsync(DashboardFilterDto filter)
        {
            var query = Scoped(filter, institutionId: null);

            var institutions = (await _institutions.GetAllListAsync())
                .Where(i => i.IsActive)
                .ToList();

            var totals = query
                .GroupBy(r => r!.InstitutionId)
                .Select(g => new
                {
                    InstitutionId = g.Key,
                    Total = g.Count(),
                    Resolved = g.Count(r => r!.Status == Resolved || r.Status == Closed)
                })
                .ToList()
                .ToDictionary(x => x.InstitutionId);

            var timing = query
                .Select(r => new
                {
                    InstitutionId = r!.InstitutionId,
                    RegistrationDate = r.RegistrationDate,
                    FirstResponseDate = r.FirstResponseDate,
                    ClosedDate = r.ClosedDate
                })
                .ToList()
                .ToLookup(x => x.InstitutionId);

            var sentiments = query
                .Where(r => r!.Sentiment != null)
                .GroupBy(r => new { InstitutionId = r!.InstitutionId, Sentiment = r.Sentiment })
                .Select(g => new { g.Key.InstitutionId, g.Key.Sentiment, Count = g.Count() })
                .ToList()
                .ToLookup(x => x.InstitutionId);

            var ranking = new List<InstitutionRankingDto>();

            foreach (var institution in institutions)
            {
                totals.TryGetValue(institution.Id, out var t);
                var rows = timing[institution.Id].ToList();

                var predominant = sentiments[institution.Id]
                    .OrderByDescending(s => s.Count)
                    .ThenByDescending(s => SentimentSeverity(s.Sentiment))   // empate: gana el más negativo
                    .Select(s => ReportLabels.Sentiment(s.Sentiment))
                    .FirstOrDefault();

                ranking.Add(new InstitutionRankingDto(
                    institution.Id,
                    institution.Name,
                    institution.Acronym,
                    t?.Total ?? 0,
                    t is null || t.Total == 0 ? 0 : Math.Round(t.Resolved * 100.0 / t.Total, 1),
                    AvgHours(rows.Where(x => x.FirstResponseDate.HasValue)
                        .Select(x => Hours(x.RegistrationDate, x.FirstResponseDate!.Value))),
                    AvgHours(rows.Where(x => x.ClosedDate.HasValue)
                        .Select(x => Hours(x.RegistrationDate, x.ClosedDate!.Value))),
                    predominant));
            }

            return new NationalDashboardDto
            {
                Total = ranking.Sum(r => r.Total),
                Ranking = ranking.OrderByDescending(r => r.Total).ThenBy(r => r.Institution).ToList(),
                TopCategories = TopByName(query, "Sin categoría"),
                TopKeywords = Keywords(query),
                Alerts = Alerts()
            };
        }

        // ------------------------------------------------------------------- Consultas

        private IQueryable<Report?> Scoped(DashboardFilterDto filter, int? institutionId)
        {
            // GetAllQueryAsync parte del DbSet: el filtro global ya excluye los reportes borrados.
            var query = _reports.GetAllQueryAsync();

            if (institutionId.HasValue)
            {
                query = query.Where(r => r!.InstitutionId == institutionId.Value);   // RN-07
            }

            if (filter.FromUtc.HasValue)
            {
                query = query.Where(r => r!.RegistrationDate >= filter.FromUtc.Value);
            }

            if (filter.ToUtcExclusive.HasValue)
            {
                query = query.Where(r => r!.RegistrationDate < filter.ToUtcExclusive.Value);
            }

            return query;
        }

        private static List<LabelCountDto> TopByName(IQueryable<Report?> query, string emptyLabel) =>
            query
                .GroupBy(r => r!.Category != null ? r.Category.Name : null)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(TopItems)
                .ToList()
                .Select(x => new LabelCountDto(x.Name ?? emptyLabel, x.Count))
                .ToList();

        private static List<LabelCountDto> ByArea(IQueryable<Report?> query) =>
            query
                .GroupBy(r => r!.Area != null ? r.Area.Name : null)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(TopItems)
                .ToList()
                .Select(x => new LabelCountDto(x.Name ?? "Sin área", x.Count))
                .ToList();

        private static List<LabelCountDto> BySource(IQueryable<Report?> query) =>
            query
                .GroupBy(r => r!.SourceChannel)
                .Select(g => new { Source = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList()
                .Select(x => new LabelCountDto(ReportLabels.Source(x.Source), x.Count))
                .ToList();

        // Orden fijo (Baja..Crítica, Positivo..Muy negativo); los valores nulos van al final como "Sin clasificar".
        private static List<LabelCountDto> Fixed(
            List<(string? Key, int Count)> rows,
            IReadOnlyList<(string Value, string Label)> options,
            string emptyLabel)
        {
            var known = rows.Where(r => r.Key != null).ToDictionary(r => r.Key!, r => r.Count);
            var list = options.Select(o => new LabelCountDto(o.Label, known.GetValueOrDefault(o.Value))).ToList();

            var none = rows.Where(r => r.Key == null).Sum(r => r.Count);
            if (none > 0)
            {
                list.Add(new LabelCountDto(emptyLabel, none));
            }

            return list;
        }

        // Tendencia histórica: reportes recibidos por mes y % de ellos ya resueltos o cerrados.
        // No depende del filtro de fechas: siempre son los últimos 12 meses (hora de RD).
        private List<TrendPointDto> Trend(int institutionId)
        {
            var today = DominicanTime.ToLocal(DateTime.UtcNow);
            var firstMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
            var startUtc = DominicanTime.StartOfDayUtc(DateOnly.FromDateTime(firstMonth));

            var rows = _reports.GetAllQueryAsync()
                .Where(r => r!.InstitutionId == institutionId && r.RegistrationDate >= startUtc)
                .GroupBy(r => new
                {
                    Year = r!.RegistrationDate.AddHours(-4).Year,    // RD es UTC-4 todo el año
                    Month = r.RegistrationDate.AddHours(-4).Month
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Received = g.Count(),
                    Resolved = g.Count(r => r!.Status == Resolved || r.Status == Closed)
                })
                .ToList()
                .ToDictionary(x => (x.Year, x.Month));

            var points = new List<TrendPointDto>();

            for (var i = 0; i < 12; i++)
            {
                var month = firstMonth.AddMonths(i);
                rows.TryGetValue((month.Year, month.Month), out var row);

                var received = row?.Received ?? 0;
                var resolved = row?.Resolved ?? 0;

                points.Add(new TrendPointDto(
                    $"{Months[month.Month - 1]} {month.Year % 100:D2}",
                    received,
                    resolved,
                    received == 0 ? 0 : Math.Round(resolved * 100.0 / received, 1)));
            }

            return points;
        }

        private static SlaDto Sla(IQueryable<Report?> query)
        {
            // Solo 3 columnas: los promedios de intervalos se calculan aquí para no depender de la traducción SQL.
            var rows = query
                .Where(r => r!.FirstResponseDate != null || r.ClosedDate != null)
                .Select(r => new
                {
                    RegistrationDate = r!.RegistrationDate,
                    FirstResponseDate = r.FirstResponseDate,
                    ClosedDate = r.ClosedDate
                })
                .ToList();

            var first = rows.Where(x => x.FirstResponseDate.HasValue)
                .Select(x => Hours(x.RegistrationDate, x.FirstResponseDate!.Value)).ToList();
            var closed = rows.Where(x => x.ClosedDate.HasValue)
                .Select(x => Hours(x.RegistrationDate, x.ClosedDate!.Value)).ToList();

            return new SlaDto(AvgHours(first), AvgHours(closed), first.Count, closed.Count);
        }

        // Mapa de calor día × hora en hora local de RD (0 = lunes .. 6 = domingo, 0..23 h).
        private static List<HeatmapCellDto> Heatmap(IQueryable<Report?> query)
        {
            var dates = query
                .Select(r => r!.RegistrationDate)
                .ToList();

            return dates
                .Select(dt => DominicanTime.ToLocal(dt))
                .GroupBy(local => new
                {
                    Day = ((int)local.DayOfWeek + 6) % 7,
                    local.Hour
                })
                .Select(g => new HeatmapCellDto(g.Key.Day, g.Key.Hour, g.Count()))
                .OrderBy(c => c.Day)
                .ThenBy(c => c.Hour)
                .ToList();
        }

        private static List<KeywordCountDto> Keywords(IQueryable<Report?> query)
        {
            var raw = query
                .Where(r => r!.Keywords != null)
                .OrderByDescending(r => r!.RegistrationDate)
                .Select(r => r!.Keywords!)
                .Take(MaxKeywordRows)
                .ToList();

            return CountTerms(raw)
                .OrderByDescending(x => x.Value)
                .ThenBy(x => x.Key)
                .Take(KeywordLimit)
                .Select(x => new KeywordCountDto(x.Key, x.Value))
                .ToList();
        }

        // Problemas que crecen en varias instituciones a la vez: mismas palabras clave, esta semana vs la anterior.
        // Ventana propia de 14 días, independiente del filtro de fechas del tablero.
        private List<TrendAlertDto> Alerts()
        {
            var now = DateTime.UtcNow;
            var weekStart = now.AddDays(-7);
            var previousStart = now.AddDays(-14);

            var rows = _reports.GetAllQueryAsync()
                .Where(r => r!.RegistrationDate >= previousStart && r.Keywords != null)
                .Select(r => new
                {
                    InstitutionId = r!.InstitutionId,
                    Keywords = r.Keywords!,
                    RegistrationDate = r.RegistrationDate
                })
                .Take(MaxAlertRows)
                .ToList();

            var terms = new Dictionary<string, (int This, int Previous, HashSet<int> Institutions)>();

            foreach (var row in rows)
            {
                var isThisWeek = row.RegistrationDate >= weekStart;

                // Un término cuenta una vez por reporte, aunque se repita dentro de su lista.
                foreach (var term in SplitTerms(row.Keywords).Distinct())
                {
                    if (!terms.TryGetValue(term, out var entry))
                    {
                        entry = (0, 0, new HashSet<int>());
                    }

                    entry.Institutions.Add(row.InstitutionId);
                    terms[term] = isThisWeek ? (entry.This + 1, entry.Previous, entry.Institutions)
                                             : (entry.This, entry.Previous + 1, entry.Institutions);
                }
            }

            return terms
                .Where(t => t.Value.Institutions.Count >= AlertMinInstitutions
                            && t.Value.This >= AlertMinCount
                            && (t.Value.Previous == 0
                                || (t.Value.This - t.Value.Previous) / (double)t.Value.Previous >= AlertGrowth))
                .OrderByDescending(t => t.Value.This)
                .ThenBy(t => t.Key)
                .Take(TopItems)
                .Select(t => new TrendAlertDto(
                    t.Key,
                    t.Value.Institutions.Count,
                    t.Value.This,
                    t.Value.Previous,
                    t.Value.Previous == 0 ? null : Math.Round((t.Value.This - t.Value.Previous) * 100.0 / t.Value.Previous, 1)))
                .ToList();
        }

        // ---------------------------------------------------------------------- Helpers

        private static IEnumerable<string> SplitTerms(string keywords) =>
            keywords
                .Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(k => k.ToLowerInvariant())
                .Where(k => k.Length >= 2);

        private static Dictionary<string, int> CountTerms(IEnumerable<string> rawKeywords)
        {
            var counts = new Dictionary<string, int>();

            foreach (var raw in rawKeywords)
            {
                foreach (var term in SplitTerms(raw).Distinct())
                {
                    counts[term] = counts.GetValueOrDefault(term) + 1;
                }
            }

            return counts;
        }

        private static double Hours(DateTime from, DateTime to) => Math.Max(0, (to - from).TotalHours);

        private static double? AvgHours(IEnumerable<double> values)
        {
            var list = values.ToList();
            return list.Count == 0 ? null : Math.Round(list.Average(), 1);
        }

        private static int SentimentSeverity(string? sentiment)
        {
            for (var i = 0; i < ReportLabels.SentimentOptions.Count; i++)
            {
                if (ReportLabels.SentimentOptions[i].Value == sentiment)
                {
                    return i;   // Positive = 0 ... VeryNegative = 3
                }
            }

            return -1;
        }
    }
}
