# Outils pour consulter les bases SQL Server LocalDB depuis le terminal.
# Chargement (une fois par terminal) :   . .\db.ps1
#
# Exemples :
#   Sql CinemaCatalogDb "SELECT * FROM Movies"
#   Tables CinemaRentalDb
#   Columns CinemaCatalogDb Movies
#   Migrations CinemaCatalogDb

function Sql([string]$Database, [string]$Query) {
    $cn = New-Object System.Data.SqlClient.SqlConnection "Server=(localdb)\mssqllocaldb;Database=$Database;Integrated Security=True"
    $da = New-Object System.Data.SqlClient.SqlDataAdapter($Query, $cn)
    $table = New-Object System.Data.DataTable
    [void]$da.Fill($table)
    $table | Format-Table -AutoSize
}

# Liste des bases présentes sur LocalDB
function Databases { Sql master "SELECT name FROM sys.databases WHERE database_id > 4 ORDER BY name" }

# Liste des tables d'une base (avec leur schéma : dbo, rental…)
function Tables([string]$Database) {
    Sql $Database "SELECT TABLE_SCHEMA, TABLE_NAME FROM INFORMATION_SCHEMA.TABLES ORDER BY TABLE_SCHEMA, TABLE_NAME"
}

# Colonnes d'une table : type, longueur, NULL autorisé
function Columns([string]$Database, [string]$Table) {
    Sql $Database "SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH AS MAX_LENGTH, IS_NULLABLE
                   FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = '$Table' ORDER BY ORDINAL_POSITION"
}

# Clés étrangères d'une base, avec leur comportement de suppression (CASCADE / NO_ACTION…)
function ForeignKeys([string]$Database) {
    Sql $Database "SELECT fk.name AS FK, OBJECT_NAME(fk.parent_object_id) AS FromTable,
                          OBJECT_NAME(fk.referenced_object_id) AS ToTable, fk.delete_referential_action_desc AS OnDelete
                   FROM sys.foreign_keys fk"
}

# Migrations appliquées sur une base
function Migrations([string]$Database) { Sql $Database "SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory" }
