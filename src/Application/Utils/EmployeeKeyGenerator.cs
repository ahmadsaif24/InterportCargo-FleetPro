using System.Security.Cryptography;
using System.Text;

namespace InterportCargo.Application.Utils;

public sealed class EmployeeKeyGenerator : IEmployeeKeyGenerator
{
    private const int KeySizeBytes = 32;

    private readonly byte[] _masterKey;

    public EmployeeKeyGenerator(IConfiguration configuration)
    {
        var raw = configuration["Security:EmployeeKeySecret"]
            ?? throw new InvalidOperationException(
                "Configuration value 'Security:EmployeeKeySecret' is missing.");

        byte[] decoded;
        try
        {
            decoded = Convert.FromBase64String(raw);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException(
                "Configuration value 'Security:EmployeeKeySecret' must be a base64 string.", ex);
        }

        if (decoded.Length != KeySizeBytes)
        {
            throw new InvalidOperationException(
                $"Configuration value 'Security:EmployeeKeySecret' must decode to {KeySizeBytes} bytes; got {decoded.Length}.");
        }

        _masterKey = decoded;
    }

    public string Encode(int employeeId, string email)
    {
        var idBytes = BitConverter.GetBytes(employeeId);
        var emailBytes = Encoding.UTF8.GetBytes(email);
        var lengthPrefix = BitConverter.GetBytes(emailBytes.Length);
        
        var payload = new byte[idBytes.Length + lengthPrefix.Length + emailBytes.Length];
        Buffer.BlockCopy(idBytes, 0, payload, 0, idBytes.Length);
        Buffer.BlockCopy(emailBytes, 0, payload, idBytes.Length, emailBytes.Length);
        Buffer.BlockCopy(lengthPrefix, 0, payload, idBytes.Length + emailBytes.Length, lengthPrefix.Length);
        
        using var hmac = new HMACSHA256(_masterKey);
        var hash = hmac.ComputeHash(payload);

        return Convert.ToHexString(hash[..4]).ToLowerInvariant();
    }
}
