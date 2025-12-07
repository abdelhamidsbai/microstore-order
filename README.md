# MicroStore Order Service

Microservice de gestion des commandes pour l'architecture microservices **MicroStore**. Ce service implémente une **Architecture Hexagonale** avec .NET 8, SQLite et le pattern **CQRS** (séparation logique des DTOs).

## Architecture

### Structure du Projet

```
MicroStore.Order/
├── MicroStore.Order.Domain/          # Couche domaine
│   ├── Entities/
│   │   └── Order.cs
│   └── Repositories/
│       └── IOrderRepository.cs
├── MicroStore.Order.Infrastructure/   # Couche infrastructure
│   ├── Data/
│   │   └── OrderDbContext.cs
│   └── Repositories/
│       └── SqliteOrderRepository.cs
├── MicroStore.Order.Api/              # Couche API
│   ├── Controllers/
│   │   └── OrdersController.cs
│   ├── Clients/
│   │   └── ProductServiceClient.cs
│   ├── Dtos/
│   │   ├── Commands/
│   │   │   └── CreateOrderCommand.cs
│   │   └── ViewModels/
│   │       └── OrderViewModel.cs
│   ├── Program.cs
│   ├── appsettings.json
│   └── appsettings.Development.json
├── Dockerfile
├── docker-compose.yml
└── README.md
```

## Technologies

- **.NET 8**
- **Entity Framework Core 8.0** avec SQLite
- **ASP.NET Core Web API**
- **Swagger/OpenAPI**
- **Docker** (multi-stage build)

## Installation et Démarrage

### Prérequis

- .NET 8 SDK
- Docker et Docker Compose (optionnel)

### Installation Locale

```bash
# Cloner le repository
git clone <repository-url>
cd microstore-order

# Restaurer les dépendances
dotnet restore

# Compiler la solution
dotnet build

# Exécuter les migrations
dotnet ef database update -p MicroStore.Order.Infrastructure -s MicroStore.Order.Api

# Démarrer l'API
cd MicroStore.Order.Api
dotnet run
```

L'API sera disponible à : `http://localhost:5000`

### Avec Docker Compose

```bash
# Construire et démarrer les services
docker-compose up -d

# Vérifier l'état des services
docker-compose ps

# Consulter les logs
docker-compose logs -f order-service
```

## API Endpoints

### Créer une Commande

**POST** `/api/orders`

**Requête :**
```json
{
  "productId": 1,
  "quantity": 2
}
```

**Réponse (201 Created) :**
```json
{
  "id": 1,
  "date": "2024-12-07T10:30:00Z",
  "total": 49.98
}
```

**Erreurs possibles :**
- `400 Bad Request` : Produit non trouvé ou erreur de communication avec le service Product
- `500 Internal Server Error` : Erreur serveur

### Récupérer Toutes les Commandes

**GET** `/api/orders`

**Réponse (200 OK) :**
```json
[
  {
    "id": 1,
    "date": "2024-12-07T10:30:00Z",
    "total": 49.98
  },
  {
    "id": 2,
    "date": "2024-12-07T11:00:00Z",
    "total": 99.99
  }
]
```

## Configuration

### appsettings.json

```json
{
  "ProductServiceUrl": "http://product-service",
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=orders.db"
  }
}
```

**Variables d'environnement :**
- `ProductServiceUrl` : URL de base du service Product (défaut: http://product-service)
- `ConnectionStrings:DefaultConnection` : Chaîne de connexion SQLite

### appsettings.Development.json

```json
{
  "ProductServiceUrl": "http://localhost:8001"
}
```

## Flux de Création d'une Commande

1. Le client envoie une requête `POST /api/orders` avec `ProductId` et `Quantity`
2. Le contrôleur `OrdersController` traite la requête
3. Le `ProductServiceClient` appelle l'API Product pour récupérer le prix
4. Le prix est multiplié par la quantité pour calculer `TotalAmount`
5. L'entité `Order` est créée et sauvegardée via le Repository
6. Un `OrderViewModel` est retourné au client

## Modèle de Données

### Entité Order

| Propriété | Type | Description |
|-----------|------|-------------|
| Id | int | Identifiant unique (clé primaire) |
| OrderDate | DateTime | Date de création de la commande |
| ProductId | int | Référence au produit commandé |
| Quantity | int | Quantité commandée |
| TotalAmount | double | Montant total de la commande |

### DTOs (Pattern CQRS)

**CreateOrderCommand** (ce que le client envoie)
```csharp
public class CreateOrderCommand
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}
```

**OrderViewModel** (ce qu'on affiche)
```csharp
public class OrderViewModel
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public double Total { get; set; }
}
```

## Communication Inter-Services

### ProductServiceClient

Client HTTP pour communiquer synchrone avec le service Product.

**Méthode :**
```csharp
Task<double> GetProductPriceAsync(int productId)
```

**Implémentation :**
- Appelle `GET /api/products/{id}` sur le service Product
- Parse la réponse JSON pour extraire la propriété `price`
- Gère les erreurs de communication

**Configuration HttpClient :**
```csharp
builder.Services.AddHttpClient<ProductServiceClient>(client =>
{
    client.BaseAddress = new Uri(productServiceUrl);
});
```

## Docker

### Dockerfile Multi-Stage

Le Dockerfile utilise 2 stages pour optimiser la taille de l'image :

1. **Stage Build** : Compile l'application
2. **Stage Runtime** : Exécute l'application (image finale plus légère)

**Build :**
```bash
docker build -t microstore-order:latest .
```

**Run :**
```bash
docker run -p 8080:8080 -e ProductServiceUrl=http://host.docker.internal:8001 microstore-order:latest
```

## Logging

Les logs sont configurés avec les niveaux suivants :

- **Development** : Debug
- **Production** : Information

Logs disponibles dans :
- Console
- Application Insights (optionnel)

## Tests

Pour tester l'API localement, utilisez **Swagger UI** :

```
http://localhost:5000/swagger/index.html
```

Ou avec `curl` :

```bash
# Créer une commande
curl -X POST http://localhost:5000/api/orders \
  -H "Content-Type: application/json" \
  -d '{"productId": 1, "quantity": 2}'

# Récupérer toutes les commandes
curl http://localhost:5000/api/orders
```

## Dépannage

### La base de données n'est pas créée

La migration est automatique via `EnsureCreated()` au démarrage de l'application.

### Erreur de connexion au service Product

Vérifiez que :
1. La variable `ProductServiceUrl` est correctement configurée
2. Le service Product est en cours d'exécution
3. Les services sont sur le même réseau (si Docker)

### Port déjà utilisé

Modifiez le port dans `docker-compose.yml` ou utilisez une variable d'environnement :

```bash
PORT=8003 docker-compose up
```

## Évolutions Futures

- [ ] Implémenter la pagination pour `GetAllAsync()`
- [ ] Ajouter la validation des DTOs avec FluentValidation
- [ ] Intégrer Message Queue (RabbitMQ, Kafka) pour la communication asynchrone
- [ ] Ajouter la persistance des événements (Event Sourcing)
- [ ] Implémenter MediatR pour CQRS complet
- [ ] Ajouter les tests unitaires et d'intégration
- [ ] Configurer CI/CD avec GitLab CI

## Contribution

Les contributions sont bienvenues ! Veuillez créer une issue ou un merge request.

## License

[Spécifier la licence]
