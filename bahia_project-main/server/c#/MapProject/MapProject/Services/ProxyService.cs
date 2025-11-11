using MapProject.Models;
using MapProject.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public class ProxyService : IProxyService
{
    private readonly JCDecauxService _jcdecauxService = new JCDecauxService();
    private readonly OpenStreetAPIService _openStreetAPIService = new OpenStreetAPIService();
    private readonly OpenRouteAPIService _openRouteAPIService = new OpenRouteAPIService();
    private readonly ItineraryService _itineraryService = new ItineraryService();
    private readonly SuggestionService _suggestionService = new SuggestionService();

    // Initialize cache instances
    private static readonly ProxyCache<List<BikeStation>> _jcdecauxCache = new ProxyCache<List<BikeStation>>(TimeSpan.FromMinutes(5));
    private static readonly ProxyCache<string> _openRouteCache = new ProxyCache<string>(TimeSpan.FromMinutes(5));
    private static readonly ProxyCache<List<dynamic>> _openStreetGeocodeCache = new ProxyCache<List<dynamic>>(TimeSpan.FromMinutes(5));
    private static readonly ProxyCache<string> _openStreetReverseCache = new ProxyCache<string>(TimeSpan.FromMinutes(5));
    private static readonly ProxyCache<List<Suggestion>> _suggestionCache = new ProxyCache<List<Suggestion>>(TimeSpan.FromMinutes(5));

    public async Task<List<BikeStation>> GetJCDecauxStations(string city)
    {
        try
        {
            string cacheKey = $"JCDecauxStations-{city}";
            return await _jcdecauxCache.Get(cacheKey, () => _jcdecauxService.GetBikeStations(city));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in GetJCDecauxStations: {ex.Message}");
            throw;
        }
    }

    public async Task<string> ComputeItinerary(double originLat, double originLon, double destinationLat, double destinationLon, bool useBike)
    {
        try
        {
            string cacheKey = $"ComputeItinerary-{originLat}-{originLon}-{destinationLat}-{destinationLon}-{useBike}";
            return await _openRouteCache.Get(cacheKey, () => _openRouteAPIService.ComputeItinerary(originLat, originLon, destinationLat, destinationLon, useBike));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in ComputeItinerary: {ex.Message}");
            throw;
        }
    }

    public async Task<string> GetOpenRouteItinerary(double originLat, double originLon, double destinationLat, double destinationLon, bool useBike)
    {
        try
        {
            string cacheKey = $"OpenRouteItinerary-{originLat}-{originLon}-{destinationLat}-{destinationLon}-{useBike}";
            return await _openRouteCache.Get(cacheKey, () => _itineraryService.ComputeItinerary(originLat, originLon, destinationLat, destinationLon, useBike));

        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in GetOpenRouteItinerary: {ex.Message}");
            throw;
        }
    }

    public async Task<string> GetOpenStreetReverseGeocode(double lat, double lon)
    {
        try
        {
            string cacheKey = $"OpenStreetReverseGeocode-{lat}-{lon}";
            return await _openStreetReverseCache.Get(cacheKey, () => _openStreetAPIService.ReverseGeocode(lat, lon));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in GetOpenStreetReverseGeocode: {ex.Message}");
            throw;
        }
    }

    public async Task<List<dynamic>> GetOpenStreetGeocode(string query)
    {
        try
        {
            string cacheKey = $"OpenStreetGeocode-{query}";
            return await _openStreetGeocodeCache.Get(cacheKey, () => _openStreetAPIService.Geocode(query));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in GetOpenStreetGeocode: {ex.Message}");
            throw;
        }
    }

    public async Task<List<Suggestion>> GetSuggestions(string query)
    {
        try
        {
            string cacheKey = $"Suggestions-{query}";
            return await _suggestionCache.Get(cacheKey, () => _suggestionService.GetSuggestions(query));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in GetSuggestions: {ex.Message}");
            throw;
        }
    }
}
