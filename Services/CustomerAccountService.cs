using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Services;

public class CustomerAccountService : ICustomerAccountService
{
    private const int StandardMembershipId = 1;

    private readonly UserManager<ApplicationUser> _users;           // base Identity
    private readonly IGenericRepository<Customer> _customers;       // base location
    private readonly IUnitOfWork _unitOfWork;

    public CustomerAccountService(UserManager<ApplicationUser> users,
                                  IGenericRepository<Customer> customers, IUnitOfWork unitOfWork)
    {
        _users = users;
        _customers = customers;
        _unitOfWork = unitOfWork;
    }

    public async Task<int?> GetCustomerIdAsync(string userId) =>
        (await _users.FindByIdAsync(userId))?.CustomerId;

    public async Task<int> EnsureCustomerAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("Utilisateur introuvable.");
        if (user.CustomerId is int existingId)
            return existingId;

        // 1re écriture : le client, dans la base location.
        var email = user.Email ?? user.UserName ?? userId;
        var customer = new Customer
        {
            Name = email.Length <= 100 ? email : email[..100],
            Email = user.Email,
            MembershipTypeId = StandardMembershipId
        };
        await _customers.AddAsync(customer);
        await _unitOfWork.SaveRentalAsync();

        // 2e écriture : son identifiant, dans la base Identity.
        user.CustomerId = customer.Id;
        var saved = false;
        try
        {
            saved = (await _users.UpdateAsync(user)).Succeeded;
        }
        finally
        {
            // Compensation : sans lien avec un compte, ce client ne servirait à rien.
            if (!saved)
            {
                _customers.Remove(customer);
                await _unitOfWork.SaveRentalAsync();
            }
        }

        return saved
            ? customer.Id
            : throw new InvalidOperationException("Le client n'a pas pu être lié au compte.");
    }
}
