package org.example;
import com.soap.client.IRoutingService;
import com.soap.client.RoutingService;
import javax.jms.*;
import org.apache.activemq.ActiveMQConnectionFactory;
import java.util.Scanner;
public class Main {
    private static final String BROKER_URL = "tcp://localhost:61616";
    private static final String QUEUE_NAME = "itineraryStepsQueue";
    public static void main(String[] args) {
        // SOAP Connection
        RoutingService routingService = new RoutingService();
        IRoutingService port = routingService.getBasicHttpBindingIRoutingService();
        try {
            // Example SOAP call
            String originLat = "48.8566";
            String originLon = "2.3522";
            String destinationLat = "51.5074";
            String destinationLon = "-0.1278";
            String mode = "bike";
            String itinerary = port.getItinerary(originLat, originLon, destinationLat, destinationLon, mode);
            System.out.println("SOAP Itinerary: " + itinerary);
        } catch (Exception e) {
            e.printStackTrace();
        }
        // ActiveMQ Connection
        ActiveMQConnectionFactory connectionFactory = new ActiveMQConnectionFactory(BROKER_URL);
        Connection connection = null;
        try {
            // Create connection and start it
            connection = connectionFactory.createConnection();
            connection.start();
            // Create session and destination
            Session session = connection.createSession(false, Session.AUTO_ACKNOWLEDGE);
            Destination destination = session.createQueue(QUEUE_NAME);
            // Create consumer
            MessageConsumer consumer = session.createConsumer(destination);
            System.out.println("Waiting for messages from ActiveMQ...");
            Scanner scanner = new Scanner(System.in);
            boolean keepRunning = true;
            while (keepRunning) {
                // Receive message
                TextMessage message = (TextMessage) consumer.receive(5000); // Timeout after 5 seconds
                if (message != null) {
                    System.out.println("Received Message: " + message.getText());
                    System.out.println("Press Enter to fetch the next message or type 'exit' to quit.");
                    String input = scanner.nextLine();
                    if ("exit".equalsIgnoreCase(input)) {
                        keepRunning = false;
                    }
                } else {
                    System.out.println("No new messages. Waiting...");
                }
            }
            System.out.println("Exiting message consumer.");
        } catch (JMSException e) {
            e.printStackTrace();
        } finally {
            // Explicitly close the connection
            if (connection != null) {
                try {
                    connection.close();
                } catch (JMSException e) {
                    e.printStackTrace();
                }
            }
        }
    }
}