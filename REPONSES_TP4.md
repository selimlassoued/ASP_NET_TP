# TP4 : Architecture en couches, Repository générique et Identity

## Partie I : Architecture, repositories, services et LINQ

Règle suivie : **Controller → Service → Repository → DbContext**. Aucun contrôleur ni service ne référence un `DbContext`.

| Couche | Rôle | Fichiers |
|---|---|---|
| Controllers | Reçoit la requête HTTP, choisit la vue | `MovieController`, `GenreController`, `CustomerController`, `RentalController`, `LinqController` |
| Services | Règles métier et requêtes LINQ | `MovieService`, `GenreService`, `CustomerService`, `RentalService`, `ReviewService` |
| Repositories | Accès aux données | `GenericRepository<T>`, `MovieRepository`, `ReviewRepository`, `UnitOfWork` |
| Data | Contextes EF Core | `ApplicationDbContext` (le `CatalogDbContext` du sujet), `RentalDbContext` |

La page `/Linq` affiche le résultat de toutes les requêtes.

### Q1. Pourquoi une `InvalidOperationException` ?

Avec un constructeur `GenericRepository(DbContext context)`, l'application s'arrête au démarrage :

```
System.InvalidOperationException: Unable to resolve service for type
'Microsoft.EntityFrameworkCore.DbContext' while attempting to activate
'AspCoreFirstApp.Repositories.GenericRepository`1[AspCoreFirstApp.Models.Genre]'.
```

`AddDbContext<ApplicationDbContext>()` enregistre le type `ApplicationDbContext`, pas sa classe de base `DbContext`. Le conteneur cherche le type exact demandé et ne trouve rien. Il ne peut pas non plus deviner : il y a deux contextes, et rien ne lui dit que `Genre` est dans l'un et `Rental` dans l'autre.

Enregistrer un seul contexte comme `DbContext` ne suffit pas : `GenericRepository<Rental>` recevrait le catalogue, qui ne connaît pas `Rental`, et échouerait à l'exécution.

**Solution choisie.** Les deux contextes sont enregistrés comme `DbContext`. Le repository les reçoit tous et garde celui dont le modèle contient `T` :

```csharp
public GenericRepository(IEnumerable<DbContext> contexts)
    : this(contexts.FirstOrDefault(c => c.Model.FindEntityType(typeof(T)) != null) ?? throw ...)
```

| Solution | Avantage | Inconvénient |
|---|---|---|
| **Choix par le modèle (retenue)** | Garde `IGenericRepository<T>` et l'enregistrement demandé ; le service ignore dans quelle base est l'entité | Une entité absente des deux contextes n'est détectée qu'à l'exécution ; ambigu si une entité est dans les deux |
| `IGenericRepository<T, TContext>` | Explicite, vérifié en partie à la compilation | Le service doit nommer le `DbContext`, donc la couche service connaît la base |
| Un repository par contexte | Très clair | Une classe et un enregistrement de plus par contexte |

### Q2. Où appeler `SaveChangesAsync()` ?

Dans une classe dédiée, `UnitOfWork`, appelée par le service.

- **Dans le repository** : chaque `AddAsync` serait enregistré seul. On ne pourrait plus grouper plusieurs modifications dans une même transaction.
- **Dans le service directement** : c'est bien lui qui sait quand l'opération est finie, mais il devrait connaître le `DbContext`.
- **Unit of Work** : le service décide du moment, sans connaître EF. Les repositories partagent le même contexte (scoped), donc une sauvegarde les couvre tous.

Il y a deux méthodes, `SaveCatalogAsync()` et `SaveRentalAsync()`, car il y a deux bases : aucune transaction EF simple ne couvre les deux.

### Q3. Pourquoi `IReviewRepository` n'hérite-t-il pas de `IGenericRepository<T>` ?

Ce contrat est pensé pour EF Core, et les avis sont dans MongoDB :

- `Update(entity)` et `Remove(entity)` marquent une entité suivie, écrite plus tard par `SaveChanges()`. Le driver MongoDB n'a pas de suivi : `InsertOneAsync` écrit immédiatement.
- `Review` n'appartient à aucun `DbContext`, donc `GenericRepository<Review>` lèverait une exception.
- Hériter obligerait à écrire des méthodes en `NotImplementedException`, ce qui viole le principe de substitution de Liskov.

Le calcul de la moyenne reste dans ce repository, car c'est un pipeline d'agrégation propre à MongoDB (`$match`, `$group`), exécuté par le serveur.

### Requête n° 4 : SQL généré et effet d'un `ToList()` trop tôt

Version correcte (`Where`, `OrderBy`, `Skip`, `Take`, puis `ToListAsync` à la fin) :

```sql
DECLARE @genreId uniqueIdentifier = '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285';
DECLARE @p int = 0;     -- Skip
DECLARE @p2 int = 2;    -- Take

SELECT [m0].[Id], [m0].[GenreId], [m0].[IsAvailable], [m0].[Name], [g].[Id], [g].[Name]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name]
    FROM [Movies] AS [m]
    WHERE [m].[IsAvailable] = CAST(1 AS bit) AND [m].[GenreId] = @genreId
    ORDER BY [m].[Name], [m].[Id]
    OFFSET @p ROWS FETCH NEXT @p2 ROWS ONLY
) AS [m0]
INNER JOIN [Genres] AS [g] ON [m0].[GenreId] = [g].[Id]
ORDER BY [m0].[Name], [m0].[Id]
```

La pagination est la ligne `OFFSET ... FETCH NEXT` : `Skip` donne `OFFSET`, `Take` donne `FETCH NEXT`.

Version avec `ToListAsync()` placé avant les filtres :

```sql
SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
```

| | Correcte | `ToList()` trop tôt |
|---|---|---|
| `WHERE`, `ORDER BY`, `OFFSET` | Dans le SQL | Absents, exécutés en mémoire |
| Lignes lues (7 films en base) | 2 | 7 |

**Exécution différée** : tant qu'on manipule un `IQueryable`, EF construit la requête sans l'envoyer. **Exécution immédiate** : `ToListAsync()` l'envoie. Tout ce qui suit travaille sur une `List` en mémoire. Le résultat affiché est le même, mais toute la table est lue.

### Requêtes 5 à 12

| N° | Méthode | Service | Point à retenir |
|---|---|---|---|
| 5 | `GetMovieListAsync` | Movie | `Select` ne lit que trois colonnes |
| 6 | `GetMovieCountByGenreAsync` | Movie | `GroupBy` seul oublie les genres sans film : on complète avec 0 |
| 7 | `SearchAsync` | Movie | Un `Where` ajouté par critère renseigné ; `ToLower` devient `LOWER(...)` en SQL |
| 8 | `CanDeleteGenreAsync` | Genre | `!Any(...)`, équivalent à `All(m => m.GenreId != id)` |
| 9 | `GetLastRentalsAsync` | Rental | `OrderByDescending` puis `Take` |
| 10 | `GetMostRentedMoviesAsync` | Rental | `GroupBy` dans une base, titres lus dans l'autre |
| 11 | `GetNeverRentedMoviesAsync` | Rental | Les Id loués sont lus d'abord, puis `!Contains` devient `NOT IN` |
| 12 | `GetAverageRentalsPerCustomerAsync` | Rental | `Count` par client puis `AVG`, clients sans location compris |

### Q4. Une requête sur deux contextes

Un `join` LINQ doit être traduit par **un** contexte, qui a **une** connexion et **un** modèle. `RentalDbContext` ne connaît pas `Movie`. EF refuse d'ailleurs une requête qui mélange deux instances de contexte.

Stratégie adoptée dans `GetRentalHistoryAsync`, en deux requêtes :

1. Lire les locations du client dans `CinemaRentalDb`.
2. Lire en une fois tous les titres nécessaires dans `CinemaCatalogDb` (`ids.Contains(m.Id)`), dans un dictionnaire.
3. Associer les deux en mémoire.

**N+1 évité** : chercher le titre dans une boucle ferait 1 requête pour les locations, plus 1 par location. Pour 100 locations, 101 requêtes au lieu de 2.

### Q5. `MovieService` en singleton

En développement, l'application refuse de démarrer :

```
System.InvalidOperationException: Cannot consume scoped service
'AspCoreFirstApp.Repositories.IMovieRepository' from singleton
'AspCoreFirstApp.Services.IMovieService'.
```

C'est une **captive dependency** : un singleton vit autant que l'application et garde prisonnier le service scoped reçu à sa création. Le `DbContext`, prévu pour une seule requête HTTP, serait partagé par tous les utilisateurs.

En environnement Production, cette vérification est désactivée. L'application démarre, et l'erreur n'apparaît que sous charge. Quatre essais de 40 requêtes simultanées sur `/Movie` ont donné entre 1 et 38 réponses 500. Ce nombre change à chaque essai, car il dépend du moment où les requêtes se croisent.

```
System.InvalidOperationException: A second operation was started on this context
instance before a previous operation completed.
```

Règle : un service ne doit jamais dépendre d'un service à durée de vie plus courte que la sienne. `ReviewRepository` peut être singleton, car il ne dépend que de `MongoClient`, conçu pour être partagé.

## Partie II : Identity

La partie II est rédigée dans le compte rendu : `Rapport/compte-rendu.html` (et `.pdf`), questions Q6 à Q11.

| Sujet | Fichiers |
|---|---|
| Utilisateur et rôles | `Models/ApplicationUser.cs`, `Models/AppRoles.cs` |
| Contexte et données initiales | `Data/AppIdentityDbContext.cs`, `Data/IdentitySeeder.cs` |
| Inscription, connexion, déconnexion | `Areas/Identity/Pages/Account/` |
| Lien compte / client (Q8) | `Services/CustomerAccountService.cs` |
| Louer, Mes locations, Détails (Q10, Q11) | `Controllers/RentalController.cs`, `Services/RentalService.cs` |
| Liste des utilisateurs | `Controllers/UserManagementController.cs` |

`Rental.ReturnedAt` a été ajouté : un film rendu garde sa ligne, donc l'historique et les statistiques sont complets.

## Partie III : scénario

Les 8 scénarios sont dans la section III du compte rendu, avec les captures dans `Rapport/captures/` (02 à 10).
