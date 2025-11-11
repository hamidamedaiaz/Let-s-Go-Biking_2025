using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json;
using MapProject.Models;
using System.IO;

namespace MapProject.Services
{
    public class JCDecauxService
    {
        private const string ApiKey = "9d957563fdacd441762179b8aded3d8b4c5a4f42";

        public async Task<List<BikeStation>> GetBikeStations(string city)
        {
            string encodedCity = Uri.EscapeDataString(city);
            string url = $"https://api.jcdecaux.com/vls/v1/stations?contract={encodedCity}&apiKey={ApiKey}";
            Console.WriteLine($"Requesting URL: {url}");

            using (var client = new WebClient())
            {
                try
                {
                    // Add User-Agent header
                    client.Headers.Add("User-Agent", "MapProject/1.0");

                    // Fetch the response
                    string json = await client.DownloadStringTaskAsync(url);

                    if (string.IsNullOrWhiteSpace(json))
                    {
                        Console.WriteLine("No data received from the API.");
                        return new List<BikeStation>();
                    }

                    // Deserialize JSON response
                    var stations = JsonConvert.DeserializeObject<List<dynamic>>(json);

                    if (stations == null || stations.Count == 0)
                    {
                        Console.WriteLine("No bike stations found.");
                        return new List<BikeStation>();
                    }

                    // Map to BikeStation objects
                    return stations.Select(station => new BikeStation
                    {
                        Name = station.name,
                        AvailableBikes = station.available_bikes,
                        BikeStands = station.bike_stands,
                        Latitude = station.position.lat,
                        Longitude = station.position.lng
                    }).ToList();
                }
                catch (WebException ex)
                {
                    // Log WebException details
                    Console.WriteLine($"Error fetching bike stations: {ex.Message}");
                    if (ex.Response != null)
                    {
                        using (var reader = new StreamReader(ex.Response.GetResponseStream()))
                        {
                            string errorResponse = await reader.ReadToEndAsync();
                            Console.WriteLine($"Error Response: {errorResponse}");
                        }
                    }
                    return new List<BikeStation>();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Unexpected error: {ex.Message}");
                    return new List<BikeStation>();
                }
            }
        }
    }
}
