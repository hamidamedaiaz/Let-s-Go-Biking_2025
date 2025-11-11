using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using MapProject.Models;

namespace MapProject.Services
{
    [ServiceContract]
    public interface IProxyService
    {
        [OperationContract]
        Task<List<BikeStation>> GetJCDecauxStations(string city);


        [OperationContract]
        Task<string> ComputeItinerary(double originLat, double originLon, double destinationLat, double destinationLon, bool useBike); // New method

        [OperationContract]
        Task<string> GetOpenRouteItinerary(double originLat, double originLon, double destinationLat, double destinationLon, bool useBike);

        [OperationContract]
        Task<string> GetOpenStreetReverseGeocode(double lat, double lon);

        [OperationContract]
        Task<List<dynamic>> GetOpenStreetGeocode(string query);

        [OperationContract]
        Task<List<Suggestion>> GetSuggestions(string query);
    }


}
