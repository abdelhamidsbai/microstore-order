# Quick Start Guide - MicroStore Order Service

## 🚀 Démarrage Rapide (5 minutes)

### 1. Cloner et Installer

```bash
# Cloner le repository
git clone <your-repo-url>
cd microstore-order

# Restaurer les dépendances
dotnet restore
```

### 2. Démarrer l'Application

#### Développement Local

```bash
# Compiler
dotnet build

# Démarrer (depuis le répertoire racine)
dotnet run --project MicroStore.Order.Api/MicroStore.Order.Api.csproj
```

L'API sera disponible à : **http://localhost:5000**  
Swagger UI : **http://localhost:5000/swagger**

#### Avec Docker

```bash
# Build l'image
docker build -t microstore-order:latest .

# Exécuter avec volume persistant
docker run -v orders_data:/data -p 8080:8080 microstore-order:latest
```

Service disponible à : **http://localhost:8080**

### 3. Tester l'API

#### Créer une Commande

```bash
curl -X POST http://localhost:5000/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "productId": 1,
    "quantity": 2
  }'
```

**Réponse attendue :**

```json
{
  "id": 1,
  "date": "2024-12-07T10:30:00Z",
  "total": 49.98
}
```

#### Récupérer toutes les Commandes

```bash
curl http://localhost:5000/api/orders
```

**Réponse attendue :**

```json
[
  {
    "id": 1,
    "date": "2024-12-07T10:30:00Z",
    "total": 49.98
  }
]
```

---

## 📁 Structure du Projet Générée

```
microstore-order/
├── MicroStore.Order.Domain/
│   ├── Entities/
│   │   └── Order.cs                 ← Modèle de données
│   └── Repositories/
│       └── IOrderRepository.cs       ← Contrat du repository
│
├── MicroStore.Order.Infrastructure/
│   ├── Data/
│   │   └── OrderDbContext.cs        ← Entity Framework DbContext
│   └── Repositories/
│       └── SqliteOrderRepository.cs  ← Implémentation SQLite
│
├── MicroStore.Order.Api/
│   ├── Clients/
│   │   └── ProductServiceClient.cs  ← Client HTTP pour Product Service
│   ├── Controllers/
│   │   └── OrdersController.cs      ← Endpoints HTTP
│   ├── Dtos/
│   │   ├── Commands/
│   │   │   └── CreateOrderCommand.cs ← DTO entrée
│   │   └── ViewModels/
│   │       └── OrderViewModel.cs    ← DTO sortie
│   ├── Program.cs                    ← Configuration DI
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   └── requests.http                 ← Test API avec REST Client
│
├── Dockerfile                         ← Docker multi-stage
├── docker-compose.yml                ← Docker Compose
├── ARCHITECTURE.md                    ← Documentation architecture
├── README.md                          ← Documentation complète
└── .gitlab-ci.yml                    ← CI/CD (GitLab)
```

---

## 🔧 Configuration

### Fichier `appsettings.json`

```json
{
  "ProductServiceUrl": "http://product-service",
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=orders.db"
  }
}
```

### Développement Local

Pour développement local, modifiez `appsettings.Development.json` :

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

## 📊 Modèle de Données

### Entité `Order`

| Propriété   | Type     | Description                   |
| ----------- | -------- | ----------------------------- |
| Id          | int      | Clé primaire (auto-increment) |
| OrderDate   | DateTime | Date/heure de création        |
| ProductId   | int      | Référence au produit          |
| Quantity    | int      | Quantité commandée            |
| TotalAmount | double   | Montant = Prix × Quantité     |

### Base de Données

- **Type** : SQLite
- **Fichier** : `orders.db` (dans le répertoire d'exécution)
- **Création** : Automatique au démarrage (`EnsureCreated()`)

---

## 🔗 Intégration avec Product Service

Ce service dépend d'un **Product Service** pour récupérer les prix.

### Endpoint appelé

```
GET http://product-service/api/products/{id}
```

### Réponse attendue

```json
{
  "id": 1,
  "name": "Laptop",
  "price": 24.99
}
```

### Configuration de l'URL

- **Production** : Définie dans `appsettings.json` → `ProductServiceUrl`
- **Développement** : `appsettings.Development.json` → `ProductServiceUrl`

---

## 🎯 Flux de Création d'une Commande

```
1. Client envoie CreateOrderCommand
   {
     "productId": 1,
     "quantity": 2
   }
   ↓
2. OrdersController.CreateOrder()
   ↓
3. ProductServiceClient.GetProductPriceAsync(1)
   → Appel HTTP à Product Service
   → Récupère price = 24.99
   ↓
4. Calcul : TotalAmount = 24.99 × 2 = 49.98
   ↓
5. Création Order
   {
     "productId": 1,
     "quantity": 2,
     "totalAmount": 49.98,
     "orderDate": "2024-12-07T10:30:00Z"
   }
   ↓
6. SqliteOrderRepository.CreateAsync(order)
   → Sauvegarde dans SQLite
   ↓
7. Retour OrderViewModel
   {
     "id": 1,
     "date": "2024-12-07T10:30:00Z",
     "total": 49.98
   }
```

---

## 🐳 Docker

### Build l'image

```bash
docker build -t microstore-order:latest .
```

### Exécuter le container

```bash
docker run -v orders_data:/data \
  -p 8080:8080 \
  -e ASPNETCORE_ENVIRONMENT=Development \
  -e ProductServiceUrl=http://host.docker.internal:8001 \
  microstore-order:latest
```

### Kubernetes

```bash
# Déployer
kubectl apply -f k8s-deployment.yaml

# Vérifier
kubectl get pods -n microstore

# Logs
kubectl logs -f deployment/order-service -n microstore
```

---

## 📝 Fichiers de Test

### Utiliser VS Code REST Client

Fichier : `MicroStore.Order.Api/requests.http`

```http
### Créer une commande
POST http://localhost:5000/api/orders
Content-Type: application/json

{
  "productId": 1,
  "quantity": 2
}

### Récupérer toutes les commandes
GET http://localhost:5000/api/orders
```

**Extension VS Code requise** : [REST Client](https://marketplace.visualstudio.com/items?itemName=humao.rest-client)

---

## 🔍 Dépannage

### Erreur : "Database is locked"

```
Solution : Fermer tous les processus utilisant orders.db
rm orders.db  # Supprimer et recréer
```

### Erreur : "Cannot connect to product-service"

```
Vérifiez que :
1. ProductServiceUrl est correcte dans appsettings.json
2. Le Product Service est en cours d'exécution
3. Les services sont sur le même réseau (Docker)
```

### Port 5000 déjà utilisé

```bash
# Option 1 : Modifier la configuration
ASPNETCORE_URLS=http://+:5001 dotnet run

# Option 2 : Utiliser un port aléatoire
dotnet run --configuration Release
```

### Build échoue

```bash
# Nettoyer et reconstruire
dotnet clean
dotnet restore
dotnet build
```

---

## 📚 Documentation Complète

Pour plus de détails, consultez :

- **`ARCHITECTURE.md`** : Documentation complète de l'architecture
- **`README.md`** : Guide d'utilisation et endpoints API

---

## ⚡ Prochaines Étapes

1. **Valider** : Créer une commande via l'API Swagger
2. **Intégrer** : Connecter avec Product Service
3. **Déployer** : Via Docker Compose ou Kubernetes
4. **Monitorer** : Ajouter Application Insights
5. **Tester** : Ajouter des tests unitaires

---

## 📞 Support

Pour des questions, consultez la documentation dans le dossier du projet ou vérifiez les logs :

```bash
# Logs avec debug complet
ASPNETCORE_ENVIRONMENT=Development dotnet run
```

---

**Bon codage ! 🎉**
