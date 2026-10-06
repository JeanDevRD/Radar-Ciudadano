using Microsoft.AspNetCore.DataProtection;
using RadarCiudadano.Core.Application.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class SecretProtector : ISecretProtector
    {
        private const string Purpose = "RadarCiudadano.SourceConfiguration.v1";

        private readonly IDataProtector _protector;

        public SecretProtector(IDataProtectionProvider provider)
        {
            _protector = provider.CreateProtector(Purpose);
        }

        public string Protect(string plainText) => _protector.Protect(plainText);

        public string Unprotect(string protectedText) => _protector.Unprotect(protectedText);
    }
}
