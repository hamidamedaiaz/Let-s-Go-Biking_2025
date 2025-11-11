using System;
using System.Linq;
using System.Threading.Tasks;
using MapProject.Models;
using MapProject.Services;

namespace MapProject.Services
{
    public class ItineraryService
    {
        public async Task<string> ComputeItinerary(double originLat, double originLon, double destinationLat, double destinationLon, bool useBike)
        {
            try
            {
                // Fetch origin and destination cities using reverse geocoding
                string originCity = await new ProxyService().GetOpenStreetReverseGeocode(originLat, originLon);
                string destinationCity = await new ProxyService().GetOpenStreetReverseGeocode(destinationLat, destinationLon);

                // Fetch bike stations asynchronously
                var originStations = await new ProxyService().GetJCDecauxStations(originCity);
                var destinationStations = await new ProxyService().GetJCDecauxStations(destinationCity);

                // Find closest stations with LINQ after awaiting the task results
                var closestOriginStation = originStations
                    .Where(station => station.AvailableBikes > 0)
                    .OrderBy(station => HaversineDistance(originLat, originLon, station.Latitude, station.Longitude))
                    .FirstOrDefault();

                var closestDestinationStation = destinationStations
                    .Where(station => station.BikeStands > station.AvailableBikes)
                    .OrderBy(station => HaversineDistance(destinationLat, destinationLon, station.Latitude, station.Longitude))
                    .FirstOrDefault();

                // Handle itineraries
                double walkingTime = 0.0;
                double bikeTime = 0.0;
                double walkingDistance = 0.0;
                double bikeDistance = 0.0;

                // Calculate walking distance and time (direct route from origin to destination)
                walkingTime = await GetWalkingTime(originLat, originLon, destinationLat, destinationLon);
                walkingDistance = await GetWalkingDistance(originLat, originLon, destinationLat, destinationLon);

                // If stations are available and useBike is true, calculate bike itinerary
                if (closestOriginStation != null && closestDestinationStation != null && useBike)
                {
                    // Bike itineraries (origin to station, station to station, station to destination)
                    string stationToStationItinerary = await new ProxyService().ComputeItinerary(
                        closestOriginStation.Latitude, closestOriginStation.Longitude,
                        closestDestinationStation.Latitude, closestDestinationStation.Longitude, true);

                    string originToStationItinerary = await new ProxyService().ComputeItinerary(
                        originLat, originLon,
                        closestOriginStation.Latitude, closestOriginStation.Longitude, false); // walking

                    string stationToDestinationItinerary = await new ProxyService().ComputeItinerary(
                        closestDestinationStation.Latitude, closestDestinationStation.Longitude,
                        destinationLat, destinationLon, false); // walking

                    // Calculate total distances and times for both walking and biking
                    bikeTime = CalculateTotalBikeTime(stationToStationItinerary, originToStationItinerary, stationToDestinationItinerary);
                    bikeDistance = CalculateTotalBikeDistance(stationToStationItinerary, originToStationItinerary, stationToDestinationItinerary);

                    // Determine preferred option and create the sentence
                    string preferredOption = walkingTime < bikeTime ?
                        $"Walking is better with a total time of {walkingTime} minutes and a distance of {walkingDistance} meters, compared to a bike time of {bikeTime} minutes and a bike distance of {bikeDistance} meters." :
                        $"Bike is better with a total time of {bikeTime} minutes and a bike distance of {bikeDistance} meters, compared to a walking time of {walkingTime} minutes and a walking distance of {walkingDistance} meters.";

                    if(walkingTime > bikeTime)
                    {
                        return Newtonsoft.Json.JsonConvert.SerializeObject(new
                        {
                            UseBike = useBike,
                            ClosestOriginStation = closestOriginStation,
                            ClosestDestinationStation = closestDestinationStation,
                            Itinerary = new
                            {
                                OriginToStation = originToStationItinerary,
                                StationToStation = stationToStationItinerary,
                                StationToDestination = stationToDestinationItinerary
                            },
                            PreferredOption = preferredOption
                        });
                    }
                    else
                    {
                        string direct = await new ProxyService().ComputeItinerary(originLat, originLon, destinationLat, destinationLon, false);
                        return Newtonsoft.Json.JsonConvert.SerializeObject(new
                        {
                            UseBike = useBike,
                            ClosestOriginStation = (BikeStation)null,
                            ClosestDestinationStation = (BikeStation)null,
                            Itinerary = direct,
                            PreferredOption = preferredOption
                        });
                    }
                }

                // Direct route if stations are unavailable or useBike is false
                string directItinerary = await new ProxyService().ComputeItinerary(originLat, originLon, destinationLat, destinationLon, useBike);
                return Newtonsoft.Json.JsonConvert.SerializeObject(new
                {
                    UseBike = useBike,
                    ClosestOriginStation = (BikeStation)null,
                    ClosestDestinationStation = (BikeStation)null,
                    Itinerary = directItinerary
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in ComputeItinerary: {ex.Message}");
                return Newtonsoft.Json.JsonConvert.SerializeObject(new
                {
                    Error = "An unexpected error occurred.",
                    Details = ex.Message
                });
            }
        }

        private static double HaversineDistance(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371e3; // Earth's radius in meters
            double phi1 = lat1 * Math.PI / 180;
            double phi2 = lat2 * Math.PI / 180;
            double deltaPhi = (lat2 - lat1) * Math.PI / 180;
            double deltaLambda = (lon2 - lon1) * Math.PI / 180;

            double a = Math.Sin(deltaPhi / 2) * Math.Sin(deltaPhi / 2) +
                       Math.Cos(phi1) * Math.Cos(phi2) *
                       Math.Sin(deltaLambda / 2) * Math.Sin(deltaLambda / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return R * c;
        }

        // Calculate total walking distance and time (direct route from origin to destination)
        private static async Task<double> GetWalkingTime(double originLat, double originLon, double destinationLat, double destinationLon)
        {
            // Make a call to the walking itinerary service (e.g., using OpenRouteService or similar API)
            string walkingItineraryJson = await new ProxyService().ComputeItinerary(
                originLat, originLon, destinationLat, destinationLon, false); // false means walking

            // Calculate and return the total walking time from the itinerary response
            return CalculateTotalTime(walkingItineraryJson);
        }

        private static async Task<double> GetWalkingDistance(double originLat, double originLon, double destinationLat, double destinationLon)
        {
            // Make a call to the walking itinerary service
            string walkingItineraryJson = await new ProxyService().ComputeItinerary(
                originLat, originLon, destinationLat, destinationLon, false); // false means walking

            // Calculate and return the total walking distance from the itinerary response
            return CalculateTotalDistance(walkingItineraryJson);
        }

        // Calculate total distance (sum of all segments)
        private static double CalculateTotalDistance(string itineraryJson)
        {
            double totalDistance = 0.0;
            try
            {
                // Parse the JSON response to extract distances
                var itinerary = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(itineraryJson);

                // Loop through the routes and segments to calculate the total distance
                foreach (var route in itinerary.routes)
                {
                    foreach (var segment in route.segments)
                    {
                        totalDistance += (double)segment.distance;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calculating total distance: {ex.Message}");
            }

            return totalDistance;
        }

        // Calculate total time (sum of all segments)
        private static double CalculateTotalTime(string itineraryJson)
        {
            double totalTime = 0.0;
            try
            {
                // Parse the JSON response to extract duration (in minutes)
                var itinerary = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(itineraryJson);

                // Loop through the routes and segments to calculate the total time
                foreach (var route in itinerary.routes)
                {
                    foreach (var segment in route.segments)
                    {
                        totalTime += (double)segment.duration / 60.0; // Convert to minutes
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calculating total time: {ex.Message}");
            }

            return totalTime;
        }

        // Calculate bike distance (origin to station, station to station, station to destination)
        private static double CalculateTotalBikeDistance(string stationToStationItinerary, string originToStationItinerary, string stationToDestinationItinerary)
        {
            double totalDistance = 0.0;

            // Calculate total distance from the bike itineraries (station to station, origin to station, and station to destination)
            totalDistance += CalculateTotalDistance(stationToStationItinerary);
            totalDistance += CalculateTotalDistance(originToStationItinerary);
            totalDistance += CalculateTotalDistance(stationToDestinationItinerary);

            return totalDistance;
        }

        private static double CalculateTotalBikeTime(string stationToStationItinerary, string originToStationItinerary, string stationToDestinationItinerary)
        {
            double totalTime = 0.0;

            // Calculate total time from the bike itineraries (station to station, origin to station, and station to destination)
            totalTime += CalculateTotalTime(stationToStationItinerary);
            totalTime += CalculateTotalTime(originToStationItinerary);
            totalTime += CalculateTotalTime(stationToDestinationItinerary);

            return totalTime;
        }
    }
}
