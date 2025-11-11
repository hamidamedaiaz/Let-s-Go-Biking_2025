document.addEventListener("DOMContentLoaded", function () {
    const API_URL = 'http://localhost:8080/';
    let map;
    let startCoordinates, destinationCoordinates;
    let drawnItems;
    let sidebarVisible = true;
    const itineraryBtn = document.getElementById("itineraryBtn");
    const sidebar = document.getElementById("sidebar");
    const notificationsContainer = document.getElementById("notifications");
    let currentPage = 1;
    let totalDirections = [];
    const itemsPerPage =   3;

    initializeMap();

    function initializeMap() {
        if (map) {
            map.off(); // Remove all event listeners
            map.remove(); // Clear the existing map
        }
        map = L.map("map").setView([43.6155549, 7.0718582], 13); // Default location
        L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
            attribution: "&copy; OpenStreetMap contributors",
        }).addTo(map);
        drawnItems = L.layerGroup().addTo(map); // Layer group to manage drawn items
    }

    itineraryBtn.addEventListener('click', function () {
    const sidebar = document.getElementById('sidebar');
    const mapElement = document.getElementById('map');

    if (sidebar.classList.contains('hidden')) {
        sidebar.classList.remove('hidden');
    } else {
        sidebar.classList.add('hidden');
    }

    // Attendre la fin de la transition avant de recalculer
    setTimeout(() => {
        map.invalidateSize(); // Recalcule la taille de la carte
    }, 200); // Correspond au temps de transition défini en CSS
});

    const modeDropdown = document.getElementById("mode");

    // Update map and directions automatically on mode change
    modeDropdown.addEventListener("change", () => {
        // Fetch itinerary with the new mode
        resetPreferredOption();
        fetchItinerary();
    });


    function resetPreferredOption() {
        const preferredOptionElement = document.getElementById("preferredOption");
        if (preferredOptionElement) {
            preferredOptionElement.textContent = ""; // Clear the preferred option text
        }
    }

    function fetchItinerary() {
        notificationsContainer.innerHTML = ""; // Clear previous notifications
        totalDirections = []; // Reset directions
        currentPage = 1; // Reset current page
    
        if (!startCoordinates || !destinationCoordinates) {
            showNotification("Please select a starting point and a destination.");
            return;
        }
    
        // Get the selected mode
        const mode = document.getElementById("mode").value; // "bike" or "pieton"
    
        // Construct the URL with the mode as a query parameter
        const url = `${API_URL}/itinerary?originLat=${startCoordinates[0]}&originLon=${startCoordinates[1]}&destinationLat=${destinationCoordinates[0]}&destinationLon=${destinationCoordinates[1]}&mode=${mode}`;
    
        fetch(url)
            .then((response) => {
                if (!response.ok) throw new Error(`Erreur : ${response.statusText}`);
                return response.json();
            })
            .then((data) => {
                const directions = extractDirections(data);
                if (directions.length > 0) {
                    totalDirections = directions; // Store the directions
                    currentPage = 1; // Reset to the first page
                    resetPreferredOption();
                    showNotifications(totalDirections); // Display notifications
                } else {
                    showNotification("Aucune direction disponible.");
                }

                if (data.PreferredOption) {
                    console.log(data.PreferredOption);
                    displayPreferredOption(data.PreferredOption);
                }
    
                drawItineraryOnMap(data);
            })
            .catch((error) => {
                console.error("Erreur lors de la récupération de l'itinéraire :", error);
                showNotification("Erreur lors de la récupération de l'itinéraire.");
            });
    }
    

    function displayPreferredOption(preferredOption) {
        const preferredOptionElement = document.getElementById("preferredOption"); // Assuming you have this element in your HTML
        preferredOptionElement.textContent = preferredOption; // Set the preferred option text
    }

    
    function drawItineraryOnMap(data) {
        const { ClosestOriginStation, ClosestDestinationStation, Itinerary } = data;
    
        // Clear previous routes and markers
        drawnItems.clearLayers();
    
        // Add start and end pins
        placePin(startCoordinates, "Starting point");
        placePin(destinationCoordinates, "Destination point");
    
        if (ClosestOriginStation || ClosestDestinationStation) {
            // Known stations: Draw each segment
            if (ClosestOriginStation) {
                placeStationIcon(
                    [ClosestOriginStation.Latitude, ClosestOriginStation.Longitude],
                    `Station de départ: ${ClosestOriginStation.Name}`
                );
            }
            if (ClosestDestinationStation) {
                placeStationIcon(
                    [ClosestDestinationStation.Latitude, ClosestDestinationStation.Longitude],
                    `Station d'arrivée: ${ClosestDestinationStation.Name}`
                );
            }
    
            // Draw each segment
            drawRouteSegment(Itinerary.OriginToStation, "green", "6 6");
            drawRouteSegment(Itinerary.StationToStation, "blue");
            drawRouteSegment(Itinerary.StationToDestination, "red", "6 6");
        } else {
            // Unknown stations: Draw the full route
            const parsedItinerary = parseItinerary(Itinerary);
            if (parsedItinerary && parsedItinerary.routes && parsedItinerary.routes[0].geometry) {
                const coordinates = decodePolyline(parsedItinerary.routes[0].geometry).map(coord => [
                    coord[0],
                    coord[1],
                ]);
                L.polyline(coordinates, {
                    color: "blue",
                    weight: 4,
                }).addTo(drawnItems);
            }
        }
    }
    
    
    
    

    function placePin(coordinates, label) {
        L.marker(coordinates).addTo(drawnItems).bindPopup(label).openPopup();
    }

    function placeStationIcon(coordinates, label) {
        const stationIcon = L.icon({
            iconUrl: './styles/images/bicycle.svg',
            iconSize: [30, 30],
            iconAnchor: [15, 30],
        });
        L.marker(coordinates, { icon: stationIcon }).addTo(drawnItems).bindPopup(label);
    }

    function drawRouteSegment(itinerary, color, dashArray = "") {
        const parsedItinerary = parseItinerary(itinerary);
        if (!parsedItinerary || !parsedItinerary.routes || !parsedItinerary.routes[0].geometry) {
            console.error("Invalid itinerary format for drawing route:", itinerary);
            return;
        }
    
        const coordinates = decodePolyline(parsedItinerary.routes[0].geometry).map(coord => [
            coord[0],
            coord[1],
        ]);
        L.polyline(coordinates, {
            color,
            weight: 4,
            dashArray,
        }).addTo(drawnItems);
    }
    

    function decodePolyline(encoded) {
        let points = [], index = 0, lat = 0, lng = 0;

        while (index < encoded.length) {
            let b, shift = 0, result = 0;
            do {
                b = encoded.charCodeAt(index++) - 63;
                result |= (b & 0x1f) << shift;
                shift += 5;
            } while (b >= 0x20);
            const deltaLat = (result & 1) ? ~(result >> 1) : (result >> 1);
            lat += deltaLat;

            shift = result = 0;
            do {
                b = encoded.charCodeAt(index++) - 63;
                result |= (b & 0x1f) << shift;
                shift += 5;
            } while (b >= 0x20);
            const deltaLng = (result & 1) ? ~(result >> 1) : (result >> 1);
            lng += deltaLng;

            points.push([lat / 1e5, lng / 1e5]);
        }

        return points;
    }

    function extractDirections(data) {
        const directions = [];
        const itineraries = [];
    
        if (data.ClosestOriginStation || data.ClosestDestinationStation) {
            // Known stations: Add each segment to the itineraries array
            itineraries.push(data.Itinerary.OriginToStation);
            itineraries.push(data.Itinerary.StationToStation);
            itineraries.push(data.Itinerary.StationToDestination);
        } else {
            // Unknown stations: Add the full Itinerary
            itineraries.push(data.Itinerary);
        }
    
        // Process each itinerary
        itineraries.forEach((itinerary) => {
            const parsedItinerary = parseItinerary(itinerary);
            if (parsedItinerary && parsedItinerary.routes && parsedItinerary.routes[0].segments) {
                parsedItinerary.routes[0].segments.forEach((segment) => {
                    segment.steps.forEach((step) => {
                        // Construire une instruction avec la distance et la durée
                        const instruction = `${step.instruction} (${(step.distance / 1000).toFixed(2)} km, ${Math.ceil(step.duration / 60)} min)`;
                        directions.push(instruction);
                    });
                });
            }
        });
        
        return directions;
    }
    function parseItinerary(itinerary) {
        if (!itinerary) return null; // Handle null or undefined
        if (typeof itinerary === "string") {
            try {
                return JSON.parse(itinerary); // Parse if it's a string
            } catch (e) {
                console.error("Failed to parse itinerary as JSON:", e);
                return null;
            }
        }
        if (typeof itinerary === "object") {
            return itinerary; // Return directly if it's already an object
        }
        console.error("Unexpected itinerary format:", itinerary);
        return null; // Handle unexpected formats
    }
    
    
    
    function showNotifications(directions) {
        notificationsContainer.innerHTML = ""; // Clear existing notifications
    
        const paginatedDirections = paginate(directions, currentPage, itemsPerPage);
    
        paginatedDirections.forEach((direction) => {
            const notification = document.createElement("div");
            notification.classList.add("notification");
            notification.textContent = direction;
    
            const closeBtn = document.createElement("button");
            closeBtn.classList.add("delete-notification");
            closeBtn.innerHTML = '<i class="fas fa-times"></i>'; // FontAwesome icon
            closeBtn.addEventListener("click", () => notification.remove());
    
            notification.appendChild(closeBtn);
            notificationsContainer.appendChild(notification);
        });
    
        setupPagination(directions.length, itemsPerPage); // Update pagination buttons
    }
    
    
    function setupPagination(totalItems, itemsPerPage) {
        const paginationContainer = document.getElementById("pagination");
        paginationContainer.innerHTML = ""; // Clear previous pagination buttons
        paginationContainer.style.display = "none"; // Hide by default

        const totalPages = Math.ceil(totalItems / itemsPerPage);

        if (totalPages > 1) {
            paginationContainer.style.display = "flex"; // Show pagination container

            // Add "Previous" button
            const prevButton = document.createElement("button");
            prevButton.innerHTML = "&larr;"; // Left arrow
            prevButton.disabled = currentPage === 1; // Disable if on the first page
            prevButton.classList.add("pagination-button");
            prevButton.addEventListener("click", () => {
                if (currentPage > 1) {
                    currentPage--;
                    showNotifications(totalDirections); // Update notifications
                }
            });
            paginationContainer.appendChild(prevButton);

            // Add "Next" button
            const nextButton = document.createElement("button");
            nextButton.innerHTML = "&rarr;"; // Right arrow
            nextButton.disabled = currentPage === totalPages; // Disable if on the last page
            nextButton.classList.add("pagination-button");
            nextButton.addEventListener("click", () => {
                if (currentPage < totalPages) {
                    currentPage++;
                    showNotifications(totalDirections); // Update notifications
                }
            });
            paginationContainer.appendChild(nextButton);
        }
    }

    
    function paginate(items, pageNumber, pageSize) {
        const startIndex = (pageNumber - 1) * pageSize;
        return items.slice(startIndex, startIndex + pageSize);
    }
    


    setupAutocomplete("start-point", function (coordinates) {
        startCoordinates = coordinates;
    });

    setupAutocomplete("destination", function (coordinates) {
        destinationCoordinates = coordinates;
    });

    document.getElementById("searchMap").addEventListener("click", fetchItinerary);

    function setupAutocomplete(inputId, callback) {
        const input = document.getElementById(inputId);
    
        input.addEventListener("input", function () {
            const query = input.value;
            if (query.length > 2) {
                const url = `${API_URL}/suggestions?query=${encodeURIComponent(query)}`;
    
                fetch(url)
                    .then((response) => response.json())
                    .then((data) => {
                        console.log("Raw API Response:", data); // Log raw response
                        const suggestions = data.map((item) => ({
                            displayName: item.display_name || "No name available", // Check for display_name
                            lat: parseFloat(item.lat),
                            lon: parseFloat(item.lon),
                        }));
                        console.log("Processed Suggestions:", suggestions); // Log processed suggestions
                        showSuggestions(inputId, suggestions, callback);
                    })
                    .catch((error) => {
                        console.error("Error fetching suggestions:", error);
                    });
            }
        });
    }
    
    

    function showNotification(message) {
        const notificationContainer = document.getElementById("notifications");
        const notification = document.createElement("div");
        notification.classList.add("notification");
        notification.textContent = message;
    
        const closeBtn = document.createElement("button");
        closeBtn.classList.add("delete-notification");
        closeBtn.innerHTML = '<i class="fas fa-times"></i>'; // FontAwesome icon
    
        closeBtn.addEventListener("click", () => notification.remove());
    
        notification.appendChild(closeBtn);
        notificationContainer.appendChild(notification);
    
        // Automatically remove notification after 5 seconds
        setTimeout(() => {
            if (notification.parentNode) {
                notification.parentNode.removeChild(notification);
            }
        }, 5000);
    }



    function showSuggestions(inputId, suggestions, callback) {
        let suggestionBox = document.getElementById(`${inputId}-suggestions`);
        if (!suggestionBox) {
            suggestionBox = document.createElement("div");
            suggestionBox.classList.add("suggestion-box");
            suggestionBox.id = `${inputId}-suggestions`;
            document.getElementById(inputId).parentElement.appendChild(suggestionBox);
        }
    
        suggestionBox.innerHTML = "";
        suggestions.forEach((suggestion) => {
            const suggestionItem = document.createElement("div");
            suggestionItem.classList.add("suggestion-item");
    
            // Ensure display_name is being accessed correctly
            suggestionItem.textContent = suggestion.displayName || "No display_name"; 
    
            suggestionItem.addEventListener("click", () => {
                document.getElementById(inputId).value = suggestion.displayName;
                callback([suggestion.lat, suggestion.lon]);
                suggestionBox.innerHTML = "";
            });
    
            suggestionBox.appendChild(suggestionItem);
        });
    }
    
    
});