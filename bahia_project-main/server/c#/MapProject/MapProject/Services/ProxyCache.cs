using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

public class ProxyCache<T>
{
    private readonly TimeSpan _defaultExpiration;
    private readonly ConcurrentDictionary<string, (T Value, DateTime Expiration)> _cache;

    public ProxyCache(TimeSpan defaultExpiration)
    {
        _defaultExpiration = defaultExpiration;
        _cache = new ConcurrentDictionary<string, (T Value, DateTime Expiration)>();
    }

    // Méthode mise à jour pour accepter les fonctions asynchrones
    public async Task<T> Get(string key, Func<Task<T>> fetchAsync)
    {
        if (_cache.TryGetValue(key, out var entry) && entry.Expiration > DateTime.UtcNow)
        {
            return entry.Value; // Retourne la valeur mise en cache si elle est encore valide
        }

        // Récupère une nouvelle valeur de manière asynchrone
        T value = await fetchAsync();
        _cache[key] = (value, DateTime.UtcNow.Add(_defaultExpiration)); // Stocke dans le cache
        return value;
    }
}
