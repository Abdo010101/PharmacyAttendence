using System.Security.Cryptography;
using System.Text;
using Isopoh.Cryptography.Argon2;
using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Infrastructure.Services;

public sealed class Argon2PasswordHasher : IPasswordHasher
{
    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var config = new Argon2Config
        {
            Type = Argon2Type.HybridAddressing, // argon2id
            Version = Argon2Version.Nineteen,
            TimeCost = 2,
            MemoryCost = 19 * 1024, // 19 MiB
            Lanes = 1,
            Threads = 1,
            Password = Encoding.UTF8.GetBytes(password),
            Salt = salt,
            HashLength = 32
        };
        return Argon2.Hash(config);
    }

    public bool Verify(string password, string passwordHash)
    {
        return Argon2.Verify(passwordHash, Encoding.UTF8.GetBytes(password));
    }
}
