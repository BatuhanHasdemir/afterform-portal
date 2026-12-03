using System.Security.Cryptography;
using System.Text;

namespace Afterform.Web.Auth;

internal sealed class AuthThrottle(TimeProvider clock)
{
    private readonly KeyedWindows loginIp = new(4096, 10, TimeSpan.FromMinutes(1));
    private readonly KeyedWindows recoveryIp = new(4096, 5, TimeSpan.FromMinutes(15));
    private readonly KeyedWindows account = new(8192, 5, TimeSpan.FromMinutes(15));
    private readonly byte[] fingerprintKey = RandomNumberGenerator.GetBytes(32);

    internal string AccountKey(string normalizedEmail) =>
        Convert.ToHexString(HMACSHA256.HashData(fingerprintKey, Encoding.UTF8.GetBytes(normalizedEmail)));

    internal int? LoginIp(string ip) => loginIp.Hit(ip, clock.GetUtcNow(), inclusive: false);
    internal int? RecoveryIp(string ip) => recoveryIp.Hit(ip, clock.GetUtcNow(), inclusive: false);
    internal int? Locked(string key) => account.Locked(key, clock.GetUtcNow());
    internal int? LoginFailed(string key) => account.Hit(key, clock.GetUtcNow(), inclusive: true);
    internal void LoginSucceeded(string key) => account.Reset(key);

    private sealed class KeyedWindows(int capacity, int limit, TimeSpan duration)
    {
        private readonly Dictionary<string, (int Count, DateTimeOffset Expires)> entries = new();
        private readonly object gate = new();

        internal int? Hit(string key, DateTimeOffset now, bool inclusive)
        {
            lock (gate)
            {
                if (!entries.TryGetValue(key, out var entry) || entry.Expires <= now)
                {
                    if (entries.Count >= capacity)
                    {
                        foreach (var expired in entries.Where(row => row.Value.Expires <= now).Select(row => row.Key).ToArray())
                            entries.Remove(expired);
                        if (entries.Count >= capacity)
                            return Retry(entries.Values.Min(row => row.Expires), now);
                    }
                    entry = (0, now + duration);
                }

                if (entry.Count >= limit)
                    return Retry(entry.Expires, now);

                var count = entry.Count + 1;
                if (inclusive && count == limit)
                    entry.Expires = now + duration;
                entries[key] = (count, entry.Expires);
                return inclusive && count == limit ? Retry(entry.Expires, now) : null;
            }
        }

        internal int? Locked(string key, DateTimeOffset now)
        {
            lock (gate)
                return entries.TryGetValue(key, out var entry) && entry.Count >= limit && entry.Expires > now
                    ? Retry(entry.Expires, now) : null;
        }

        internal void Reset(string key)
        {
            lock (gate)
                entries.Remove(key);
        }

        private static int Retry(DateTimeOffset expiry, DateTimeOffset now) =>
            Math.Max(1, (int)Math.Ceiling((expiry - now).TotalSeconds));
    }
}
