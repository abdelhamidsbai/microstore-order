# Architecture Summary - MicroStore Order Service

## Vue d'Ensemble

Le service `MicroStore.Order` est un microservice .NET 8 implémentant une **Architecture Hexagonale** pour gérer les commandes dans une architecture microservices.

## Les 3 Couches Principales

### 1. **Domain Layer** (`MicroStore.Order.Domain`)

**Responsabilité :** Contenir la logique métier pure

**Composants :**

- **Entité `Order`** : Représente une commande avec ses propriétés (Id, OrderDate, ProductId, Quantity, TotalAmount)
- **Interface `IOrderRepository`** : Contrat du repository (abstraction de la persistance)

**Points clés :**

- Aucune dépendance externe (pas d'Entity Framework, pas d'ASP.NET)
- Réutilisable par n'importe quelle implémentation

---

### 2. **Infrastructure Layer** (`MicroStore.Order.Infrastructure`)

**Responsabilité :** Implémenter les détails techniques (base de données, ORM)

**Composants :**

- **`OrderDbContext`** : Contexte Entity Framework Core configurable pour SQLite
  - Configuration de l'entité Order (clés, types, précision)
  - Migrations automatiques via `EnsureCreated()`
- **`SqliteOrderRepository`** : Implémentation de `IOrderRepository`
  - `CreateAsync(order)` : Sauvegarde une commande
  - `GetAllAsync()` : Récupère toutes les commandes

**Points clés :**

- Dépend du Domain, mais le Domain ne dépend pas d'Infrastructure
- Utilise Entity Framework Core pour l'accès aux données
- Facilement testable via injection de dépendance

---

### 3. **API Layer** (`MicroStore.Order.Api`)

**Responsabilité :** Exposer les endpoints HTTP et orchestrer les cas d'usage

**Composants :**

#### DTOs (Pattern CQRS - Séparation Commande/Requête)

- **`CreateOrderCommand`** : DTO reçu du client
  - `productId` : ID du produit
  - `quantity` : Quantité
- **`OrderViewModel`** : DTO retourné au client
  - `id` : ID de la commande
  - `date` : Date de création
  - `total` : Montant total

#### Services

- **`ProductServiceClient`** : Client HTTP synchrone
  - Appelle `GET /api/products/{id}` sur le service Product
  - Parse la réponse JSON pour extraire le `price`
  - Gère les erreurs de communication
  - Configuré dans `Program.cs` avec injection de dépendance

#### Contrôleurs

- **`OrdersController`** : Expose les endpoints
  - `POST /api/orders` : Crée une commande
    1. Appelle ProductServiceClient pour le prix
    2. Calcule TotalAmount = price × quantity
    3. Crée et sauvegarde l'Order via le Repository
    4. Retourne OrderViewModel avec code 201
  - `GET /api/orders` : Récupère toutes les commandes

**Points clés :**

- DTOs séparent les requêtes (CreateOrderCommand) des réponses (OrderViewModel)
- Logique d'orchestration centralisée dans le contrôleur
- Communication inter-services via ProductServiceClient

---

## Flux de Création d'une Commande

```
1. Client
   ↓
2. OrdersController.CreateOrder(CreateOrderCommand)
   ├→ ProductServiceClient.GetProductPriceAsync(productId)
   │  └→ HTTP GET /api/products/{id} (Product Service)
   ├→ TotalAmount = price × quantity
   └→ IOrderRepository.CreateAsync(Order)
      └→ OrderDbContext.SaveChangesAsync() (SQLite)
   ↓
3. OrderViewModel (201 Created)
   ↓
4. Client
```

---

## Configuration (Program.cs)

### Injection de Dépendances

```csharp
// DbContext avec SQLite
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlite(connectionString));

// Repository
builder.Services.AddScoped<IOrderRepository, SqliteOrderRepository>();

// HttpClient avec ProductServiceClient
builder.Services.AddHttpClient<ProductServiceClient>(client =>
{
    client.BaseAddress = new Uri(productServiceUrl);
});
```

### Migration Automatique

```csharp
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    dbContext.Database.EnsureCreated();  // Crée la BD si elle n'existe pas
}
```

---

## Fichiers de Configuration

### `appsettings.json` (Production)

```json
{
  "ProductServiceUrl": "http://product-service",
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=/data/orders.db"
  }
}
```

### `appsettings.Development.json` (Développement)

```json
{
  "ProductServiceUrl": "http://localhost:8001",
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  }
}
```

---

## Communication Inter-Services

### ProductServiceClient

- **Type :** HTTP Synchrone
- **Endpoint appelé :** `GET /api/products/{id}`
- **Réponse attendue :**
  ```json
  {
    "id": 1,
    "name": "Laptop",
    "price": 24.99
  }
  ```
- **Parsing :** Extraie `price` via JsonDocument

### Avantages de cette approche

✅ Simple et facile à comprendre
✅ Communication synchrone garantit la cohérence
✅ Pas de dépendance à une message queue

### Inconvénients (Évolutions futures)

⚠️ Couplage serré si Product Service est down
⚠️ Latence ajoutée à chaque commande

---

## Docker Multi-Stage

### Stage 1 : BUILD

- Image : `mcr.microsoft.com/dotnet/sdk:8.0`
- Action : Compile l'application

### Stage 2 : RUNTIME

- Image : `mcr.microsoft.com/dotnet/aspnet:8.0` (plus légère)
- Action : Exécute l'application compilée

### Configuration

- **Connection String** : `/data/orders.db` (volume à configurer en K8s ou à runtime)
- **Port** : 8080 (HTTP)
- **Health Check** : GET `/api/orders`

### Avantages

- Image finale plus petite (~200MB vs ~500MB)
- Pas d'outils de build en production
- Ready for Kubernetes deployment
- Meilleure sécurité

---

## Avantages de cette Architecture

### Architecture Hexagonale

✅ **Testabilité** : Domain et Infrastructure testables indépendamment
✅ **Maintenabilité** : Chaque couche a une responsabilité claire
✅ **Évolutivité** : Facile de remplacer SQLite par PostgreSQL
✅ **Réutilisabilité** : Domain peut être réutilisé dans d'autres projets

### Pattern CQRS (Séparation DTOs)

✅ **Clarté** : Distinction entre entrée et sortie
✅ **Flexibilité** : DTOs peuvent évoluer indépendamment
✅ **Validation** : Possibilité de valider les commands différemment

### Communication Synchrone

✅ **Simplicité** : Facile à implémenter et à comprendre
✅ **Cohérence** : Garantit la consistance des données
⚠️ **Limitation** : Dépend de la disponibilité du service Product

---

## Évolutions Futures Recommandées

1. **Communication Asynchrone**

   - Intégrer RabbitMQ ou Kafka
   - Pattern SAGA pour les transactions distribuées

2. **CQRS Complet**

   - Ajouter MediatR pour dispatcher commands et queries
   - Séparer modèle d'écriture et de lecture

3. **Validation**

   - FluentValidation pour les DTOs
   - Custom validation rules

4. **Pagination & Filtrage**

   - Ajouter params à `GetAllAsync()`
   - Implémentation de spécifications

5. **Authentification & Autorisation**

   - JWT tokens
   - Roles-based access control (RBAC)

6. **Tests**

   - Unit tests pour Repository et Controller
   - Integration tests avec test databases
   - Contract tests pour ProductServiceClient

7. **Monitoring & Observabilité**

   - Application Insights
   - Structured logging avec Serilog
   - Distributed tracing avec OpenTelemetry

8. **Event Sourcing**
   - Persist Order events pour audit trail
   - Replay events pour reconstruction d'état

---

## Points d'Entrée Principaux

| Fichier                    | Responsabilité                       |
| -------------------------- | ------------------------------------ |
| `Program.cs`               | Configuration de l'application et DI |
| `OrdersController.cs`      | Endpoints HTTP et orchestration      |
| `OrderDbContext.cs`        | Modélisation de la base de données   |
| `SqliteOrderRepository.cs` | Accès aux données                    |
| `ProductServiceClient.cs`  | Communication inter-services         |

---

## Commandes Utiles

```bash
# Compiler
dotnet build

# Exécuter
dotnet run -p MicroStore.Order.Api

# Tests (une fois implémentés)
dotnet test

# Docker build
docker build -t microstore-order:latest .

# Docker run avec volume
docker run -v orders_data:/data -p 8080:8080 microstore-order:latest

# Kubernetes deployment
kubectl apply -f k8s-deployment.yaml
```

---

## Déploiement

### Docker

```bash
docker build -t microstore-order:latest .
docker run -v orders_data:/data -p 8080:8080 microstore-order:latest
```

### Kubernetes

```bash
kubectl apply -f k8s-deployment.yaml
```

Le fichier `k8s-deployment.yaml` configure :

- ConfigMap pour `appsettings.json`
- PersistentVolumeClaim pour la base SQLite (`/data`)
- Deployment avec 2 replicas
- Service ClusterIP
- HorizontalPodAutoscaler (2-5 replicas)

---

**Version :** 1.0  
**Date :** Décembre 2024  
**Framework :** .NET 8  
**Architecture :** Hexagonale + CQRS
