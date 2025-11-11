using System;
using System.IO;
using System.Net;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.Threading.Tasks;
using Newtonsoft.Json;
using MapProject.Services;
using System.Linq;
using System.ServiceModel.Channels;
using Apache.NMS;
using Apache.NMS.ActiveMQ;
using Apache.NMS.ActiveMQ.Commands;


namespace MapProject
{
    class Program
    {
        static async Task Main(string[] args)
        {
            // Start the SOAP Proxy Service in a separate thread
            _ = Task.Run(() => StartProxyServer());

            // Start the HTTP Routing Server in a separate thread
            _ = Task.Run(() => StartServer());

            // Start the SOAP Routing Service
            _ = Task.Run(() => StartRoutingSOAPService());

            Console.WriteLine("All services are running. Press Enter to exit...");
            Console.ReadLine();
        }


        public static void StartProxyServer()
        {
            Uri baseAddress = new Uri("http://localhost:8082/ProxyService");

            try
            {
                using (ServiceHost host = new ServiceHost(typeof(ProxyService), baseAddress))
                {
                    if (!host.Description.Behaviors.Any(b => b is ServiceMetadataBehavior))
                    {
                        ServiceMetadataBehavior smb = new ServiceMetadataBehavior
                        {
                            HttpGetEnabled = true
                        };
                        host.Description.Behaviors.Add(smb);
                    }

                    var binding = new BasicHttpBinding
                    {
                        MaxReceivedMessageSize = 52428800, // 50 MB
                        MaxBufferSize = 52428800,
                        MaxBufferPoolSize = 52428800,
                        Security = { Mode = BasicHttpSecurityMode.None },
                        OpenTimeout = TimeSpan.FromMinutes(2),
                        CloseTimeout = TimeSpan.FromMinutes(2),
                        SendTimeout = TimeSpan.FromMinutes(5),
                        ReceiveTimeout = TimeSpan.FromMinutes(5)
                    };

                    host.AddServiceEndpoint(typeof(IProxyService), binding, "");
                    host.AddServiceEndpoint(ServiceMetadataBehavior.MexContractName,
                        MetadataExchangeBindings.CreateMexHttpBinding(), "mex");

                    Console.WriteLine("Starting the SOAP Proxy Service...");
                    host.Open();
                    Console.WriteLine($"SOAP Proxy Service is running at {baseAddress}");

                    Console.WriteLine("Press Enter to terminate the service.");
                    Console.ReadLine();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting SOAP Proxy Service: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
            }
        }

        public static async Task StartServer()
        {
            HttpListener listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:8080/");

            try
            {
                listener.Start();
                Console.WriteLine("HTTP Routing Server started at http://localhost:8080/");

                while (true)
                {
                    var context = await listener.GetContextAsync().ConfigureAwait(false);
                    _ = Task.Run(() => HandleRequest(context));
                }
            }
            catch (HttpListenerException ex)
            {
                Console.WriteLine($"HTTP Listener Error: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
            }
        }

        public static void StartRoutingSOAPService()
        {
            Uri baseAddress = new Uri("http://localhost:8083/RoutingSOAPService");

            try
            {
                using (ServiceHost host = new ServiceHost(typeof(RoutingService), baseAddress))
                {
                    if (!host.Description.Behaviors.Any(b => b is ServiceMetadataBehavior))
                    {
                        ServiceMetadataBehavior smb = new ServiceMetadataBehavior
                        {
                            HttpGetEnabled = true
                        };
                        host.Description.Behaviors.Add(smb);
                    }

                    var binding = new BasicHttpBinding
                    {
                        MaxReceivedMessageSize = 52428800, // 50 MB
                        MaxBufferSize = 52428800,
                        MaxBufferPoolSize = 52428800,
                        Security = { Mode = BasicHttpSecurityMode.None },
                        OpenTimeout = TimeSpan.FromMinutes(2),
                        CloseTimeout = TimeSpan.FromMinutes(2),
                        SendTimeout = TimeSpan.FromMinutes(5),
                        ReceiveTimeout = TimeSpan.FromMinutes(5)
                    };

                    host.AddServiceEndpoint(typeof(IRoutingService), binding, "");
                    host.AddServiceEndpoint(ServiceMetadataBehavior.MexContractName,
                        MetadataExchangeBindings.CreateMexHttpBinding(), "mex");

                    Console.WriteLine("Starting the Routing SOAP Service...");
                    host.Open();
                    Console.WriteLine($"Routing SOAP Service is running at {baseAddress}");

                    Console.WriteLine("Press Enter to terminate the service.");
                    Console.ReadLine();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting Routing SOAP Service: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
            }
        }


        private static IProxyService CreateProxyClient()
        {
            try
            {
                var binding = new BasicHttpBinding
                {
                    MaxReceivedMessageSize = 52428800, // 50 MB
                    MaxBufferSize = 52428800,
                    MaxBufferPoolSize = 52428800,
                    Security = { Mode = BasicHttpSecurityMode.None },
                    OpenTimeout = TimeSpan.FromMinutes(2),
                    CloseTimeout = TimeSpan.FromMinutes(2),
                    SendTimeout = TimeSpan.FromMinutes(5),
                    ReceiveTimeout = TimeSpan.FromMinutes(5)
                };

                var endpoint = new EndpointAddress("http://localhost:8082/ProxyService");
                var factory = new ChannelFactory<IProxyService>(binding, endpoint);
                return factory.CreateChannel();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating Proxy Client: {ex.Message}");
                throw;
            }
        }

        private static void PublishItineraryStepsToActiveMQ(string itineraryJson)
        {
            string brokerUri = "tcp://localhost:61616"; // ActiveMQ broker URI
            string queueName = "itineraryStepsQueue";   // Target queue name for steps

            IConnection connection = null;
            Apache.NMS.ISession session = null;
            IMessageProducer producer = null;

            try
            {
                Console.WriteLine("Creating ActiveMQ connection factory...");
                IConnectionFactory factory = new ConnectionFactory(brokerUri);

                Console.WriteLine("Creating ActiveMQ connection...");
                connection = factory.CreateConnection("admin", "admin"); // Default credentials
                connection.Start();
                Console.WriteLine("Connection started.");

                // Create a session
                Console.WriteLine("Creating session...");
                session = connection.CreateSession(AcknowledgementMode.AutoAcknowledge);

                // Target or create the queue
                Console.WriteLine($"Accessing queue: {queueName}...");
                IDestination destination = session.GetQueue(queueName);

                // Create a message producer
                Console.WriteLine("Creating message producer...");
                producer = session.CreateProducer(destination);
                producer.DeliveryMode = MsgDeliveryMode.Persistent; // Ensure messages persist

                // Parse the JSON and determine the case
                var itinerary = JsonConvert.DeserializeObject<dynamic>(itineraryJson);

                if (itinerary.UseBike == true && itinerary.ClosestOriginStation != null && itinerary.ClosestDestinationStation != null)
                {
                    // Case 1: Stations are found
                    Console.WriteLine("Case 1: Sending station-to-station steps...");

                    var steps = new[]
                    {
                itinerary.Itinerary.OriginToStation,
                itinerary.Itinerary.StationToStation,
                itinerary.Itinerary.StationToDestination
            };

                    foreach (var stepJson in steps)
                    {
                        var step = JsonConvert.DeserializeObject<dynamic>(stepJson.ToString());
                        foreach (var route in step.routes)
                        {
                            foreach (var segment in route.segments)
                            {
                                foreach (var stepDetail in segment.steps)
                                {
                                    string stepMessage = JsonConvert.SerializeObject(stepDetail);
                                    Console.WriteLine($"Sending step: {stepMessage}");
                                    ITextMessage textMessage = session.CreateTextMessage(stepMessage);
                                    producer.Send(textMessage);
                                }
                            }
                        }
                    }
                }
                else
                {
                    // Case 2: No stations are found
                    Console.WriteLine("Case 2: Sending origin-to-destination steps...");

                    var steps = JsonConvert.DeserializeObject<dynamic>(itinerary.Itinerary.ToString());
                    foreach (var route in steps.routes)
                    {
                        foreach (var segment in route.segments)
                        {
                            foreach (var stepDetail in segment.steps)
                            {
                                string stepMessage = JsonConvert.SerializeObject(stepDetail);
                                Console.WriteLine($"Sending step: {stepMessage}");
                                ITextMessage textMessage = session.CreateTextMessage(stepMessage);
                                producer.Send(textMessage);
                            }
                        }
                    }
                }
            }
            catch (Apache.NMS.NMSException nmsEx)
            {
                Console.WriteLine($"ActiveMQ-specific error: {nmsEx.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error while publishing itinerary steps to ActiveMQ: {ex.Message}");
            }
            finally
            {
                // Explicitly clean up resources
                if (producer != null)
                {
                    try { producer.Dispose(); } catch (Exception ex) { Console.WriteLine($"Error disposing producer: {ex.Message}"); }
                }
                if (session != null)
                {
                    try { session.Dispose(); } catch (Exception ex) { Console.WriteLine($"Error disposing session: {ex.Message}"); }
                }
                if (connection != null)
                {
                    try { connection.Dispose(); } catch (Exception ex) { Console.WriteLine($"Error disposing connection: {ex.Message}"); }
                }
            }
        }



        public static async Task HandleRequest(HttpListenerContext context)
        {
            string path = context.Request.Url.AbsolutePath;
            string responseString = "";
            IProxyService proxyClient = null;

            context.Response.AddHeader("Access-Control-Allow-Origin", "*");
            context.Response.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            context.Response.AddHeader("Access-Control-Allow-Headers", "Content-Type");

            try
            {
                proxyClient = CreateProxyClient();

                switch (path)
                {
                    case "/jcdecaux/stations":
                        string city = context.Request.QueryString["city"];
                        if (string.IsNullOrWhiteSpace(city))
                        {
                            context.Response.StatusCode = 400;
                            responseString = "{\"error\": \"City parameter is required.\"}";
                        }
                        else
                        {
                            var stations = await proxyClient.GetJCDecauxStations(city).ConfigureAwait(false);
                            responseString = JsonConvert.SerializeObject(stations);
                            context.Response.StatusCode = 200;
                        }
                        break;

                    case "/suggestions":
                        string query = context.Request.QueryString["query"];
                        if (string.IsNullOrWhiteSpace(query))
                        {
                            context.Response.StatusCode = 400;
                            responseString = "{\"error\": \"Query parameter is required.\"}";
                        }
                        else
                        {
                            var suggestions = await proxyClient.GetSuggestions(query).ConfigureAwait(false);
                            responseString = JsonConvert.SerializeObject(suggestions);
                            context.Response.StatusCode = 200;
                        }
                        break;

                    case "/itinerary":
                        string originLat = context.Request.QueryString["originLat"];
                        string originLon = context.Request.QueryString["originLon"];
                        string destinationLat = context.Request.QueryString["destinationLat"];
                        string destinationLon = context.Request.QueryString["destinationLon"];
                        string mode = context.Request.QueryString["mode"];

                        if (!string.IsNullOrWhiteSpace(originLat) && !string.IsNullOrWhiteSpace(originLon) &&
                            !string.IsNullOrWhiteSpace(destinationLat) && !string.IsNullOrWhiteSpace(destinationLon) &&
                            !string.IsNullOrWhiteSpace(mode))
                        {
                            try
                            {
                                // Parse the input parameters
                                double parsedOriginLat = double.Parse(originLat, System.Globalization.CultureInfo.InvariantCulture);
                                double parsedOriginLon = double.Parse(originLon, System.Globalization.CultureInfo.InvariantCulture);
                                double parsedDestinationLat = double.Parse(destinationLat, System.Globalization.CultureInfo.InvariantCulture);
                                double parsedDestinationLon = double.Parse(destinationLon, System.Globalization.CultureInfo.InvariantCulture);
                                bool useBike = mode.Equals("bike", StringComparison.OrdinalIgnoreCase);

                                // Step 1: Call Proxy SOAP to get itinerary
                                Console.WriteLine("Fetching itinerary from SOAP proxy...");
                                string itinerary = await proxyClient.GetOpenRouteItinerary(
                                    parsedOriginLat, parsedOriginLon,
                                    parsedDestinationLat, parsedDestinationLon,
                                    useBike
                                );

                                // Step 2: Publish the itinerary to ActiveMQ
                                Console.WriteLine("Publishing itinerary to ActiveMQ...");
                                PublishItineraryStepsToActiveMQ(itinerary);

                                // Return the itinerary JSON as received
                                responseString = itinerary; // Directly return the raw itinerary JSON
                                context.Response.StatusCode = 200; // OK
                            }
                            catch (FormatException ex)
                            {
                                responseString = JsonConvert.SerializeObject(new
                                {
                                    message = "Query parameters must be valid numbers.",
                                    success = false
                                });
                                context.Response.StatusCode = 400; // Bad Request
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error: {ex.Message}");
                                responseString = JsonConvert.SerializeObject(new
                                {
                                    message = "An unexpected error occurred while processing the request.",
                                    success = false
                                });
                                context.Response.StatusCode = 500; // Internal Server Error
                            }
                        }
                        else
                        {
                            responseString = JsonConvert.SerializeObject(new
                            {
                                message = "Missing required query parameters.",
                                success = false
                            });
                            context.Response.StatusCode = 400; // Bad Request
                        }
                        break;


                    case "/itinerary_old":
                        // Directly pass the request through the Proxy Service
                        string originLatitude = context.Request.QueryString["originLat"];
                        string originLongitude = context.Request.QueryString["originLon"];
                        string destinationLatitude = context.Request.QueryString["destinationLat"];
                        string destinationLongitude = context.Request.QueryString["destinationLon"];
                        string travelMode = context.Request.QueryString["mode"];

                        if (string.IsNullOrWhiteSpace(originLatitude) || string.IsNullOrWhiteSpace(originLongitude) ||
                            string.IsNullOrWhiteSpace(destinationLatitude) || string.IsNullOrWhiteSpace(destinationLongitude) ||
                            string.IsNullOrWhiteSpace(travelMode))
                        {
                            context.Response.StatusCode = 400;
                            responseString = "{\"error\": \"Missing required query parameters.\"}";
                        }
                        else
                        {
                            double parsedOriginLatitude = double.Parse(originLatitude, System.Globalization.CultureInfo.InvariantCulture);
                            double parsedOriginLongitude = double.Parse(originLongitude, System.Globalization.CultureInfo.InvariantCulture);
                            double parsedDestinationLatitude = double.Parse(destinationLatitude, System.Globalization.CultureInfo.InvariantCulture);
                            double parsedDestinationLongitude = double.Parse(destinationLongitude, System.Globalization.CultureInfo.InvariantCulture);
                            bool useBicycle = travelMode.Equals("bike", StringComparison.OrdinalIgnoreCase);

                            responseString = await proxyClient.GetOpenRouteItinerary(
                                parsedOriginLatitude, parsedOriginLongitude,
                                parsedDestinationLatitude, parsedDestinationLongitude,
                                useBicycle
                            ).ConfigureAwait(false);

                            context.Response.StatusCode = 200;
                        }
                        break;


                    default:
                        responseString = "{\"error\": \"Invalid endpoint.\"}";
                        context.Response.StatusCode = 404;
                        break;
                }

                context.Response.ContentType = "application/json";
                using (var writer = new StreamWriter(context.Response.OutputStream))
                {
                    writer.Write(responseString);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling request: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                context.Response.StatusCode = 500;
                context.Response.ContentType = "application/json";
                using (var writer = new StreamWriter(context.Response.OutputStream))
                {
                    writer.Write("{\"error\": \"An unexpected error occurred.\"}");
                }
            }
            finally
            {
                if (proxyClient is ICommunicationObject commObject)
                {
                    try { commObject.Close(); } catch { commObject.Abort(); }
                }

                context.Response.Close();
            }
        }

    }
}
