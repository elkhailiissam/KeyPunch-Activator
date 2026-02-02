using System;
using System.Security.Cryptography;
using System.Text;

namespace KeyPunchActivator.App.Utilities
{
    public static class DeviceFingerprint
    {
        public static string Generate()
        {
            try
            {
                var payload = $"{Environment.MachineName}|{Environment.UserDomainName}|{Environment.UserName}|{Environment.OSVersion}";
                var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
                return Convert.ToHexString(bytes);
            }
            catch
            {
                return Guid.NewGuid().ToString("N");
            }
        }
    }
}

