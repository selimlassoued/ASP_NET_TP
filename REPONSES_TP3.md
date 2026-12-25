# TP3 – Relations, Seed Data, DbContext : parties 1 et 2

## Partie 1 – Finalisation des bases de données

### 1.1 Retirer Customer du catalogue

Le catalogue (`ApplicationDbContext`, base **CinemaDb**) ne contient que `Movies` et `Genres`. `Customer` avait été placé dès le TP2 dans le contexte de location, il n'y avait donc rien à supprimer.

```powershell
dotnet ef migrations add CatalogV2 --context ApplicationDbContext --output-dir Migrations/Catalog
dotnet ef database update --context ApplicationDbContext
```

La migration `CatalogV2` générée est **vide** (`Up()` et `Down()` sans instruction). EF compare le modèle C# au snapshot `ApplicationDbContextModelSnapshot.cs` : il ne trouve aucune différence, donc il n'y a rien à exécuter sur la base.

Cette migration vide est conservée dans `Archive/TP3-partie1/Migrations/`. À la partie 3, le passage des Id de genre en `Guid` a imposé un historique de catalogue neuf, et le `CatalogV2` actuel de `Migrations/Catalog` crée le schéma complet (voir partie 3).

`--context` est obligatoire : avec deux DbContext dans le projet, l'outil répond sinon « More than one DbContext was found ».

### 1.2 Ajouter MembershipType au contexte de location

Entités du `RentalDbContext` (base **CinemaRentalDb**, schéma `rental`) :

```
MembershipType 1 ──── N Customer 1 ──── N Rental ····> Movie (autre base, référence logique)
```

| Classe | Points importants |
|---|---|
| `MembershipType` | `[Required, StringLength(50)]` sur `Name`, ce qui donne une colonne `nvarchar(50) NOT NULL` |
| `Customer` | `[StringLength(100)]` donne `nvarchar(100)`. `string? Email` donne une colonne nullable. `[EmailAddress]` est une validation uniquement, sans effet sur la colonne. `MembershipTypeId` est la clé étrangère, `MembershipType` la navigation, `Rentals` la collection inverse. |
| `Rental` | `MovieId` est un simple `int`. Il n'y a pas de clé étrangère SQL possible vers une autre base, donc aucune propriété de navigation. |

#### Relations : convention et API Fluent

Par **convention**, EF détecte seul la relation grâce à la paire `MembershipTypeId` / `MembershipType`. Comme la clé étrangère est un `int` non nullable, la relation est obligatoire et EF choisit **`DeleteBehavior.Cascade`** par défaut.

On a configuré les relations explicitement avec l'**API Fluent** dans `OnModelCreating` pour choisir **`Restrict`** :

```csharp
modelBuilder.Entity<Customer>()
    .HasOne(c => c.MembershipType).WithMany()
    .HasForeignKey(c => c.MembershipTypeId)
    .OnDelete(DeleteBehavior.Restrict);

modelBuilder.Entity<Rental>()
    .HasOne(r => r.Customer).WithMany(c => c.Rentals)
    .HasForeignKey(r => r.CustomerId)
    .OnDelete(DeleteBehavior.Restrict);
```

| DeleteBehavior | Effet si on supprime le parent | Notre choix |
|---|---|---|
| `Cascade` | Les enfants sont supprimés avec lui | Dangereux ici : supprimer un client effacerait tout son historique de locations |
| `Restrict` / `NoAction` | SQL Server refuse la suppression tant qu'il existe des enfants | **Choisi** : on ne peut supprimer ni un abonnement utilisé, ni un client ayant des locations |
| `SetNull` | La clé étrangère des enfants passe à NULL | Impossible ici, car `MembershipTypeId` est un `int` non nullable |

#### Migration générée : `AddMembershipType`

```powershell
dotnet ef migrations add AddMembershipType --context RentalDbContext --output-dir Migrations/Rental
dotnet ef database update --context RentalDbContext
```

Ordre des opérations produites par EF :

1. `DropForeignKey` Rentals → Customers. Une contrainte ne se modifie pas : on la supprime pour la recréer en `Restrict`.
2. `AlterColumn Name` : `nvarchar(max)` devient `nvarchar(100)`. C'est l'origine de l'avertissement « may result in the loss of data » : un nom de plus de 100 caractères serait tronqué.
3. `AddColumn Email` (nullable) et `AddColumn MembershipTypeId` (`defaultValue: 0`).
4. `CreateTable MembershipTypes` puis `InsertData` Standard / Premium / Gold.
5. `UpdateData` : les clients existants passent à `MembershipTypeId = 1`.
6. `AddForeignKey` Customers → MembershipTypes et Rentals → Customers, tous deux en `Restrict`.

**Problème rencontré :** les clients existants reçoivent `MembershipTypeId = 0`, et aucun abonnement n'a l'Id 0. La clé étrangère aurait donc échoué. C'est pourquoi les `MembershipType` ont été semés **dès cette migration**, et pas seulement à la partie 3. EF crée la contrainte **en dernier**, une fois que toutes les lignes pointent vers un abonnement existant.

**Deux contextes, donc deux historiques :** chaque base a sa propre table `__EFMigrationsHistory`, son propre snapshot et son propre dossier (`Migrations/Catalog`, `Migrations/Rental`).

---

## Partie 2 – Clients : affichage et formulaire d'ajout

### 2.1 Index : deux façons de charger les données

`CustomerController` reçoit `RentalDbContext` par injection de dépendances, via le constructeur. `/Customer` utilise la méthode 1 et `/Customer?mode=select` la méthode 2. Le SQL est affiché sur la page grâce à `ToQueryString()`, qui renvoie la requête **sans l'exécuter**.

**Méthode 1 : `Include`** (chargement des entités complètes)

```csharp
_db.Customers.AsNoTracking()
    .Include(c => c.MembershipType)
    .OrderBy(c => c.Name)
    .ToListAsync();
```
SQL réellement généré :
```sql
SELECT [c].[Id], [c].[Email], [c].[MembershipTypeId], [c].[Name],
       [m].[Id], [m].[DiscountPercent], [m].[Name]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

**Méthode 2 : `Select` vers un ViewModel** (projection)

```csharp
_db.Customers.OrderBy(c => c.Name)
    .Select(c => new CustomerListItemViewModel {
        Id = c.Id, Name = c.Name, Email = c.Email,
        MembershipName = c.MembershipType!.Name,
        DiscountPercent = c.MembershipType.DiscountPercent })
    .ToListAsync();
```
SQL réellement généré :
```sql
SELECT [c].[Id], [c].[Name], [c].[Email], [m].[Name] AS [MembershipName], [m].[DiscountPercent]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

**Que remarque-t-on ?**

- Les deux méthodes produisent **une seule requête** avec une jointure. Il n'y a pas de requête par client (pas de problème « N+1 »).
- C'est un **`INNER JOIN`** parce que la relation est obligatoire (`int MembershipTypeId` non nullable). Avec un `int?`, EF aurait généré un `LEFT JOIN`.
- `Include` lit **7 colonnes** : toutes les colonnes des deux tables, pour reconstruire des objets `Customer` et `MembershipType` complets. `Select` n'en lit **que 5**, celles réellement affichées. C'est moins de données transférées.
- Avec `Select`, pas besoin d'écrire `Include` : EF déduit la jointure de `c.MembershipType.Name`.
- Le `ORDER BY` est exécuté par SQL Server, pas en mémoire.

**Effet de `AsNoTracking()` :**

- Par défaut, EF enregistre chaque entité chargée dans son *change tracker*, avec une copie de ses valeurs d'origine, pour détecter les modifications au moment de `SaveChanges()`.
- `AsNoTracking()` désactive ce suivi : c'est moins de mémoire et c'est plus rapide. C'est adapté à une page en lecture seule.
- **Le SQL envoyé est identique** avec ou sans : la différence est uniquement côté application.
- Une entité chargée sans suivi qu'on modifie n'est pas sauvegardée par `SaveChanges()`.
- Avec une projection `Select` vers un ViewModel, `AsNoTracking()` est inutile : on ne récupère pas des entités, donc il n'y a rien à suivre.

Le log `Microsoft.EntityFrameworkCore.Database.Command` (dans `appsettings.json`) affiche aussi dans la console chaque requête **réellement exécutée**. C'est l'équivalent de `LogTo(Console.WriteLine)`.

### 2.2 Formulaire d'ajout d'un client

- **GET `Create`** : `LoadMemberships()` remplit `ViewBag.Memberships` avec des `SelectListItem` (texte = nom, valeur = Id), affichés par `<select asp-for="MembershipTypeId" asp-items="@ViewBag.Memberships">`.
- **POST `Create`** :
  - `[ValidateAntiForgeryToken]` protège contre le CSRF.
  - `[Bind("Name,Email,MembershipTypeId")]` n'accepte que ces champs (protection contre le sur-postage).
  - Si `ModelState` est invalide, on **recharge la liste** des abonnements (`ViewBag` est vide à chaque requête) et on réaffiche le formulaire.
  - Sinon : `Add`, `SaveChanges` (un `INSERT`), puis redirection vers `Index` (pattern Post-Redirect-Get).

### 2.3 ModelState et `ViewBag.Errors`

`ModelState` est rempli **avant** l'exécution de l'action, pendant la liaison du formulaire :

- **Erreurs de liaison** : une valeur impossible à convertir, par exemple du texte dans un champ `int`.
- **Erreurs de validation** : les attributs `[Required]`, `[EmailAddress]`, `[StringLength]`…

Le code ajouté :

```csharp
ViewBag.Errors = ModelState.Values          // une entrée par champ du formulaire
    .SelectMany(v => v.Errors)              // aplatit toutes les erreurs de tous les champs
    .Select(e => e.ErrorMessage)            // ne garde que le texte du message
    .ToList();
```

La vue affiche cette liste en rouge **en haut du formulaire**. C'est l'équivalent manuel de `<div asp-validation-summary="All">`. Les balises `<span asp-validation-for>` affichent en plus chaque erreur **sous son champ**.

Résultat réel, avec un nom vide, l'email `abc` et `xyz` envoyé comme abonnement :

- The Name field is required. *(validation `[Required]`)*
- The Email field is not a valid e-mail address. *(validation `[EmailAddress]`)*
- La valeur « xyz » n'est pas valide pour MembershipTypeId. *(erreur de liaison : « xyz » n'est pas un `int`. Ce message a été traduit en français dans `Program.cs`, voir partie 4.1)*

Les scripts de validation côté client ne sont pas inclus dans la vue : toutes ces erreurs sont produites **par le serveur**, via `ModelState`.

---

## Partie 3 – Seed Data

### Organisation des bases (travail du TP2 conservé)

| Base | Contexte | Migrations | Contenu |
|---|---|---|---|
| `CinemaDb` | *(TP2, plus utilisée par l'application)* | `Archive/TP2/Migrations/` (exclues de la compilation) | Base du TP2 intacte, Id de genre en `int` |
| `CinemaCatalogDb` | `ApplicationDbContext` (`DefaultConnection`) | `Migrations/Catalog/` : `CatalogV2`, `SeedCatalog` | Catalogue du TP3, Id de genre en `Guid` |
| `CinemaRentalDb` | `RentalDbContext` (`DefaultConnection2`) | `Migrations/Rental/` : `InitialRental`, `AddMembershipType`, `SeedRental` | Location |

**Pourquoi une nouvelle base pour le catalogue ?** Le TP3 fait passer `Genre.Id` de `int` à `Guid`. SQL Server ne sait pas convertir une colonne `int IDENTITY` en `uniqueidentifier`, et le seed des films (Id 1, 2, 3) entrait en conflit avec les films existants. Plutôt que de détruire la base du TP2, on a créé `CinemaCatalogDb` avec un historique de migrations neuf. Les films ajoutés pendant le TP2 y ont été recopiés avec les mêmes Id, pour que les locations et les avis MongoDB restent cohérents.

**Piège rencontré :** pour mettre à jour le snapshot, `dotnet ef` cherche dans tout le projet un fichier nommé `ApplicationDbContextModelSnapshot.cs`, même dans un dossier exclu de la compilation. Il avait donc réécrit le snapshot archivé du TP2. Solution : le snapshot du TP2 est renommé `ApplicationDbContextModelSnapshot_TP2.cs`.

### Seed du catalogue (`ApplicationDbContext.OnModelCreating`)

- Les genres sont lus depuis `Data/Seed/genres.json`, qui contient des Guid fixes. Le `.csproj` contient `CopyToOutputDirectory=PreserveNewest` : sans cette ligne, le fichier n'est pas copié dans `bin/` et la lecture échoue.
- Les films sont semés avec des **clés primaires explicites** (1, 2, 3), et uniquement la **clé étrangère** `GenreId`, jamais la navigation `Genre`.
- **Correction du code du TP :** `var Science-fiction = …` ne compile pas, car le tiret est interdit dans un nom de variable. On a écrit `scienceFiction`.
- **Guid fixes, jamais `Guid.NewGuid()`** : `OnModelCreating` s'exécute à chaque démarrage et à chaque commande `dotnet ef`. Un Guid aléatoire changerait à chaque fois, et EF générerait un `DELETE` suivi d'un `INSERT` à chaque nouvelle migration.

Migration `SeedCatalog` générée : uniquement des `InsertData` (3 genres et 3 films). Pour les films, EF active automatiquement `IDENTITY_INSERT`.

### Seed de la location (`RentalDbContext.OnModelCreating`)

- `MembershipType` : Standard 0 %, Premium 10 %, Gold 20 %.
- `Customer` : Amal Ben Salah (Premium) et Youssef Trabelsi (Standard).

Migration `SeedRental` générée, qui illustre parfaitement la règle « modifier le seed produit un UPDATE ou un DELETE » :
- `UpdateData` des clients 1 et 2 (« Customer 1 » devient « Amal Ben Salah »…) ;
- `DeleteData` du client 3, qui n'existe plus dans le seed.

**Chaque contexte sème ses propres tables** : le catalogue ne peut pas semer des clients, car ils n'existent pas dans son modèle.

---

## Partie 4 – Gestion d'un film

### 4.1 Ajout d'un film (`MovieController.Create`)

| Exigence | Implémentation |
|---|---|
| Liste des genres depuis `ApplicationDbContext` | `PopulateGenresAsync()` : `SelectList(genres, "Id", "Name")` dans `ViewBag.GenreId` |
| Validation en français | `[Required(ErrorMessage = "Le nom du film est obligatoire.")]`, `[StringLength(100, MinimumLength = 2, ErrorMessage = "…entre 2 et 100 caractères.")]`. Les erreurs de liaison (genre vide, valeur non convertible) sont traduites dans `Program.cs` via `ModelBindingMessageProvider`. |
| Genre valide | Un `Guid` n'est jamais « vide » pour `[Required]` (il vaut `Guid.Empty`). On vérifie donc dans le contrôleur que le genre existe (`ValidateGenreAsync`). |
| `IsAvailable = true` à la création, non saisi | `[Bind("Name,GenreId")]` ignore tout champ `IsAvailable` envoyé, et le contrôleur force `movie.IsAvailable = true`. Testé : un POST avec `IsAvailable=false` crée bien un film disponible. |
| Anti-falsification et redirection | `[ValidateAntiForgeryToken]`, puis `RedirectToAction(nameof(Index))` |
| Nom du genre affiché, pas son Guid | `Include(m => m.Genre)` dans `Index`, et `@item.Genre?.Name` dans la vue |

Résultat réel avec le nom « A » et sans genre :
- Le nom du film doit contenir entre 2 et 100 caractères.
- Ce champ est obligatoire.

`Edit` ne permet plus de modifier `IsAvailable` : la disponibilité est gérée uniquement par les locations.

### 4.2 Location d'un film : une opération sur deux bases (`RentalService`)

`RentalService` est enregistré en **Scoped** dans `Program.cs`, parce qu'il utilise les deux DbContext, eux-mêmes Scoped. `RentAsync(movieId, customerId)` :

1. Vérifie que le client existe (base location) et que le film existe et est disponible (base catalogue).
2. **Catalogue** : `movie.IsAvailable = false`, puis `SaveChanges`.
3. **Location** : ajout d'une ligne `Rental`, puis `SaveChanges`.

**Pourquoi ce n'est pas atomique :** deux DbContext signifient deux connexions et deux transactions indépendantes. Si l'étape 3 échoue après l'étape 2, le film resterait « loué » sans aucune location. Deux protections :

- **Concurrence optimiste** : `IsAvailable` est déclaré jeton de concurrence (`.IsConcurrencyToken()`). EF génère alors :
  ```sql
  UPDATE [Movies] SET [IsAvailable] = @p0
  WHERE [Id] = @p1 AND [IsAvailable] = @p2;   -- @p2 = la valeur lue (true)
  ```
  Si quelqu'un a loué le film entre la lecture et l'écriture, 0 ligne est modifiée. EF lève alors `DbUpdateConcurrencyException`, et le service répond « Ce film vient d'être loué par quelqu'un d'autre ». Testé avec deux requêtes simultanées sur le même film : **une seule location** a été enregistrée.
- **Compensation** : si l'insertion de la `Rental` échoue, le service remet `IsAvailable = true` dans le catalogue. Il annule ainsi « à la main » la première écriture, puisqu'aucune transaction ne peut le faire. Même principe pour `ReturnAsync` : si la remise en disponibilité échoue, la location supprimée est recréée.

**Action `Rent`** (POST, `[ValidateAntiForgeryToken]`) dans `MovieController` : elle appelle le service et transmet le résultat via `TempData` (« Film loué avec succès. » ou le message d'erreur). Dans la vue `Details`, le formulaire « Louer » n'est affiché **que si `IsAvailable` est vrai**. Sinon, la page affiche « Loué » et le nom du locataire.

**Cohérence entre bases faite par le code :** aucune clé étrangère ne peut relier `Rental.MovieId` à `Movies`. On refuse donc dans `DeleteConfirmed` la suppression d'un film en cours de location.

---

## Partie 5 – MongoDB : avis des clients

`ReviewService` (singleton autour de `MongoClient`, collection `reviews` de la base `CinemaReviews`) :

| Besoin | Méthode | Équivalent shell MongoDB |
|---|---|---|
| Tous les avis d'un film | `GetByMovieAsync(movieId)` | `db.reviews.find({ MovieId: 1 }).sort({ CreatedAt: -1 })` |
| Insérer un avis | `AddAsync(review)` | `db.reviews.insertOne({ … })` |
| Moyenne des notes | `GetAverageRatingAsync(movieId)` | `db.reviews.aggregate([{ $match: { MovieId: 1 } }, { $group: { _id: "$MovieId", average: { $avg: "$Rating" }, count: { $sum: 1 } } }])` |

La moyenne est calculée **par le serveur MongoDB** (pipeline d'agrégation `$match` puis `$group`), sans rapatrier tous les avis en C#.

**Structure variable :** `Comment`, `Tags`, `Spoiler` et `Language` portent `[BsonIgnoreIfNull]`. Un avis sans commentaire ni spoiler n'a tout simplement pas ces champs dans son document. `[BsonIgnoreExtraElements]` permet de relire des documents qui auraient des champs inconnus. Aucune migration n'est nécessaire pour ajouter un champ.

**`MovieController.Details`** charge, dans un `MovieDetailsViewModel` :
1. le film et son genre depuis **SQL Server** (`CinemaCatalogDb`) ;
2. les locataires et la liste des clients pour le bouton « Louer » depuis **SQL Server** (`CinemaRentalDb`) ;
3. les avis, la moyenne et le nombre d'avis depuis **MongoDB**.

La vue affiche la moyenne (« ★ 3,5 / 5 (2 avis) »), les avis (un commentaire marqué spoiler est masqué dans un `<details>`, la langue est affichée en badge) et le formulaire **« Donner un avis »** : nom, note de 1 à 5 vérifiée côté serveur, langue, étiquettes, commentaire, case spoiler.

Si MongoDB est arrêté, seule la section des avis affiche un avertissement : le film et la location restent utilisables.

### Bilan : trois façons de persister

| | SQL Server + EF (catalogue) | SQL Server + EF (location) | MongoDB (avis) |
|---|---|---|---|
| Schéma | Fixe, migrations | Fixe, migrations séparées | Libre, aucune migration |
| Relations | Clés étrangères, `Include` | Clés étrangères internes à la base | Référence logique `MovieId` |
| Intégrité entre bases | — | `Rental.MovieId` vérifié par le code | `Review.MovieId` vérifié par le code |
| Transactions | ACID via `SaveChanges` | ACID via `SaveChanges`, mais aucune transaction commune avec le catalogue : concurrence optimiste et compensation | Atomique par document |
| Seed | `HasData` + migration | `HasData` + migration | Aucun (insertion directe) |
