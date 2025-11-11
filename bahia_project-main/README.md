***Introduction*** 

Ce projet permet aux utilisateurs de planifier des trajets optimisés combinant marche et vélos JCDecaux, grâce à une interface intuitive et une architecture efficace intégrant un cache intelligent pour réduire les appels externes. Cette application repose sur une architecture modulaire avec : 

- Un frontend interactif pour les utilisateurs (index.html / script.js / styles.css) 
- Un **backend**, orchestrant les interactions entre les services REST, SOAP et les APIs externes. 
- Une messagerie asynchrone utilisant **ActiveMQ** pour la gestion des étapes d’itinéraires.
- Des interactions avec des APIs externes pour le géocodage, la récupération de données des stations de vélos, et le calcul des itinéraires.![](Aspose.Words.14a26545-acef-45c1-9c3d-93bf1a899d97.001.png)

### **Exécution du Projet**

Pour exécuter ce projet, suivez les étapes suivantes :

1. **Préparer l'environnement :**
   - Assurez-vous d'avoir ActiveMQ installé sous le chemin suivant : `C:/ActiveMQ`.

2. **Exécuter le projet :**
   - Rendez-vous dans le répertoire du projet.
   - Exécutez le fichier batch `run_servers.bat` fourni dans le dépôt. Ce fichier s’assurera de démarrer le backend et de configurer les connexions nécessaires.

---


***Fonctionnalités Principales***

- **Recherche des stations proches** : Identifie les stations JC Decaux les plus proches du point d'origine (avec des vélos disponibles) et de la destination (avec des places libres).
- **Proposition d’un itinéraire optimisé :** 

  Génère un itinéraire basé sur le mode de transport choisi par l'utilisateur (vélo ou piéton). 

  Pour le mode vélo, l’itinéraire se compose de trois segments : marche vers la station d'origine, trajet à vélo entre les stations, et marche finale jusqu'à la destination.

- **Comparaison des modes :** 

  Compare les temps et distances des deux modes pour proposer la solution la plus avantageuse. Si un mode est plus rapide ou plus court, un message est envoyé à l'utilisateur pour le recommander.

  **Exemple :** Mode vélo recommandé : 

  "L’utilisation d’un vélo est plus rapide pour cet itinéraire. Temps estimé : 15 minutes." 

- **Affichage des instructions détaillées :**

  Fournit des étapes claires de l'itinéraire, incluant le temps estimé, la distance à parcourir, et les instructions spécifiques pour chaque segment (marche ou vélo).![](Aspose.Words.14a26545-acef-45c1-9c3d-93bf1a899d97.002.png)

***Architecture :*** 

Le **frontend** se limite à l’interface utilisateur et aux requêtes, tandis que toute la **logique métier** (calcul des itinéraires, gestion des modes, appels API) est centralisé dans le **backend**. Cela garantit une séparation claire des responsabilités, une meilleure maintenabilité et une extensibilité sans impact sur les composants existants.

***Frontend :*** 

Index.html / script.js / styles.css : Fournissent une interface utilisateur simple et intuitive.

Leaflet.js : Permet l’affichage d’une carte interactive avec des marqueurs représentant les stations JC Decaux et les itinéraires.

***Backend :*** 

1. *Services REST* 
- RoutingService : 

-Gère les requêtes du frontend pour calculer les itinéraires. 

-Coordonne les appels aux services backend (REST ou SOAP) pour récupérer les données nécessaires. 

- OpenRouteAPIService : 

-Envoie des requêtes à l'API OpenRouteService pour calculer les itinéraires optimisés. 

- OpenStreetAPIService : 

-Effectue des appels aux services de géocodage et de géocodage inversé d’OpenStreetMap. 

2. *Services SOAP* 
- ProxyService : 
- Agir comme une passerelle en centralisant les appels SOAP vers des APIs externes. Il collabore étroitement avec le **ItineraryService**, , qui pilote la logique métier :identifie les données nécessaires à chaque itinéraire, délègue les appels externes au **ProxyService**, puis utilise les réponses obtenues pour calculer les itinéraires et effectuer d'autres traitements spécifiques.Implémente un système de cache pour réduire les appels redondants. 
- RoutingSOAPService : 
- Fournit un accès SOAP aux fonctionnalités de calcul d’itinéraires. 

*c.App.config* 

Dans le fichier **App.config**, des modifications ont été apportées pour assurer le bon fonctionnement du **ProxyService**. Ces changements incluent la configuration des **endpoints** SOAP pour pointer vers les APIs externes, l'ajout d'un **binding** basicHttpBinding adapté pour gérer les échanges de données, et la gestion des métadonnées (MEX) pour permettre la génération dynamique de clients. 

*d.Modeles :* 

Les données récupérées depuis les APIs externes sont transformées depuis le JSON en objets C# structurés données pour une manipulation claire et efficace . 

- **BikeStation** : Représente une station JC Decaux avec les vélos et places disponibles. 
- **RouteDetails** : Définit les points géographiques d’un itinéraire (latitude, longitude). 
- **Suggestion** : Fournit des résultats d’autocomplétion pour les lieux. 

e-Services Externes : 

Le backend interagit avec plusieurs APIs externes pour récupérer les données nécessaires : JCDecauxService /OpenRouteService  /OpenStreetMapService f. Packages Le backend utilise plusieurs bibliothèques pour ses fonctionnalités : 

- Newtonsoft.Json : Gère la sérialisation et désérialisation des objets JSON pour les APIs REST. 
- Apache.NMS / Apache.NMS.ActiveMQ : Permet la communication avec ActiveMQ pour la messagerie. 
- SharpZipLib : Ajoute la prise en charge des fichiers compressés, utile pour gérer les réponses volumineuses. 

***Messagerie ActiveMQ :*** 

- Connexion avec le backend : Le backend utilise le protocole TCP pour communiquer avec le serveur ActiveMQ (généralement à l’adresse tcp://localhost:61616). 
- Publication des messages : 

  Chaque étape de l’itinéraire est sérialisée au format JSON et envoyée dans la file d’attente. 

***Client JAVA (Consumer) :*** 

Le client Java agit exclusivement comme un consumer dans l’architecture. Il se connecte à la file d’attente ActiveMQ pour récupérer, de manière asynchrone, les messages publiés par le backend. Ces messages contiennent les étapes des itinéraires calculés, qui sont ensuite traitées et affichées sous forme d’instructions détaillées. Cette approche garantit une communication fluide entre le backend et le client, tout en exploitant la puissance d'ActiveMQ pour une gestion asynchrone des données. (Chaque clic sur **Entrée** entraîne la consommation d’une instruction spécifique, permettant un traitement étape par étape des itinéraires.) 
