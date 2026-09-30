using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Domain.Common
{
    public class PageResult <T>
    {
        public required List<T> Items { get; set; }
        public required int TotalCount { get; set; }
        public required int Page { get; set; }
        public required int PageSize { get; set; }

        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
