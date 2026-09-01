namespace RadarCiudadano.Core.Domain.Common
{
    public class BaseEntityIdName<TKey>
    {
        public required TKey Id { get; set; }
        public required string Name { get; set; }
    }
}
