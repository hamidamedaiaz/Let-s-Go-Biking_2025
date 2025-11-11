using System.ServiceModel;

[ServiceContract]
public interface IRoutingService
{
    [OperationContract]
    string GetItinerary(string originLat, string originLon, string destinationLat, string destinationLon, string mode);
}
