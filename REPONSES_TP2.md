# TP2 – Entity Framework Core & CRUD : réponses

## Partie avancée 1 – Deux DbContext

| Contexte | Base | Entités | Migrations |
|---|---|---|---|
| `ApplicationDbContext` | `CinemaDb` (`DefaultConnection`) | Movie, Genre | `Migrations/` |
| `RentalDbContext` | `CinemaRentalDb` (`DefaultConnection2`), schéma `rental` | Customer, Rental | `Migrations/Rental/` |

Observations :

- **Commandes EF** : avec deux contextes, `--context` devient obligatoire :
  `dotnet ef migrations add X --context RentalDbContext --output-dir Migrations/Rental`
  puis `dotnet ef database update --context RentalDbContext`. Chaque base a sa propre table `__EFMigrationsHistory` et son propre snapshot.
- **Pas de relation entre contextes** : `Rental.MovieId` n'est qu'un entier. Pas de clé étrangère, pas de `Include(r => r.Movie)`, pas de jointure SQL entre les deux bases. Dans `RentalController.Index`, on lit les locations, puis les titres dans le catalogue, et la jointure se fait en mémoire.
- **Intégrité** : rien n'empêche de supprimer un film encore loué ; la base de location garde alors un `MovieId` orphelin (la vue affiche « film introuvable »).
- **Transactions** : louer un film fait deux `SaveChanges` (insertion dans `rental.Rentals` puis `Movies.IsAvailable = false`). Ce sont deux connexions et deux transactions indépendantes. Si la seconde échoue, la première n'est pas annulée. Pour rendre l'opération atomique, il faudrait une transaction distribuée, ou une compensation (Saga / Outbox).
- **`DbContextOptions<T>` générique** : il est indispensable ici. Avec la version non générique, le conteneur DI ne saurait pas quelles options (quelle chaîne de connexion) injecter dans quel contexte.
- **Migration `IsAvailable`** : EF génère `defaultValue: false` pour une colonne `bit NOT NULL`. L'initialiseur C# `= true` n'est pas une valeur par défaut SQL. On a corrigé la migration à `true` pour que les films existants restent disponibles.

## Partie avancée 2 – MongoDB (avis clients)

Implémentation : package `MongoDB.Driver`, section `MongoDb` dans `appsettings.json`, `ReviewService` (singleton autour de `MongoClient`), document `Review` (note, auteur, commentaire et étiquettes facultatifs). Les avis s'affichent et s'ajoutent depuis la page Détails d'un film.

Changements constatés par rapport à EF Core / SQL Server :

| Aspect | SQL Server + EF Core | MongoDB |
|---|---|---|
| **Schéma** | Fixe, défini par les classes et appliqué par les migrations (`CREATE TABLE`, `ALTER TABLE`). | Pas de schéma imposé : chaque document peut avoir des champs différents (`Comment` / `Tags` absents si vides, `[BsonIgnoreExtraElements]` pour tolérer des champs inconnus). |
| **Migrations** | `dotnet ef migrations add` / `database update` obligatoires à chaque changement de modèle. | Aucun outil de migration : la base et la collection sont créées à la première insertion. L'évolution des documents se gère dans le code (valeurs par défaut, scripts ponctuels). |
| **Accès aux données** | `DbContext`, `DbSet`, change tracking, `SaveChanges()` (unit of work). | Pas de DbContext ni de suivi des modifications : appels directs `Find`, `InsertOneAsync`, `UpdateOneAsync`… chaque opération part immédiatement. |
| **Relations** | Clés étrangères, `Include`, jointures. | Pas de jointure automatique. `Review.MovieId` est une référence logique vers SQL Server : on lit le film côté SQL et les avis côté Mongo. On privilégie l'imbrication (dénormalisation) des données lues ensemble. |
| **Transactions** | ACID, implicites dans `SaveChanges`. | Écriture atomique par document. Les transactions multi-documents existent mais exigent un *replica set* (impossible sur un `mongod` autonome comme ici). Aucune transaction ne couvre à la fois SQL Server et MongoDB. |
| **Identifiants** | `int` IDENTITY générés par SQL Server. | `ObjectId` généré par le driver (`[BsonId]`). |
| **Cycle de vie / DI** | `AddDbContext` (scoped). | `MongoClient` est thread-safe et enregistré en singleton. |
| **Disponibilité** | Base obligatoire pour l'application. | Si MongoDB est arrêté, seuls les avis sont indisponibles : la page Détails affiche un avertissement (timeout réduit à 3 s). |

## Lancer MongoDB en local

```powershell
& "$env:USERPROFILE\Downloads\mongodb-win32-x86_64-windows-8.2.0\bin\mongod.exe" --dbpath "$env:USERPROFILE\mongo-data"
```
