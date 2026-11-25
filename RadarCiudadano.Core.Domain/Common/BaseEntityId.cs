namespace RadarCiudadano.Core.Domain.Common
{
    public class BaseEntityId<TKey>
    {
        public required TKey Id { get; set; }
    }
}
