using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Helpers
{
    public abstract class DominicanTime
    {
        private static readonly TimeSpan Offset = TimeSpan.FromHours(-4);

        // Muestra una fecha guardada en UTC en hora de República Dominicana.
        public static DateTime ToLocal(DateTime utc) =>
            new(utc.Ticks + Offset.Ticks, DateTimeKind.Unspecified);

        // Medianoche (hora RD) de una fecha, expresada en UTC. Sirve para filtrar por rango de fechas.
        public static DateTime StartOfDayUtc(DateOnly localDate) =>
            DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue) - Offset, DateTimeKind.Utc);
    }
}
