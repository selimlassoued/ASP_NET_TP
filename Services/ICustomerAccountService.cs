namespace AspCoreFirstApp.Services;

// Lien entre un compte (base Identity) et un client (base location).
public interface ICustomerAccountService
{
    // Null si le compte n'a pas encore de client.
    Task<int?> GetCustomerIdAsync(string userId);

    // Renvoie le client du compte, et le crée s'il n'existe pas encore.
    Task<int> EnsureCustomerAsync(string userId);
}
