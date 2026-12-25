using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModel;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _memberships;
    private readonly IUnitOfWork _unitOfWork;

    public CustomerService(IGenericRepository<Customer> customers,
                           IGenericRepository<MembershipType> memberships, IUnitOfWork unitOfWork)
    {
        _customers = customers;
        _memberships = memberships;
        _unitOfWork = unitOfWork;
    }

    // TP3, méthode 1 : Include charge les entités complètes
    public async Task<(List<CustomerListItemViewModel> Customers, string Sql)> GetListWithIncludeAsync()
    {
        var query = _customers.Query().Include(c => c.MembershipType).OrderBy(c => c.Name);

        var customers = await query.ToListAsync();
        var list = customers.Select(c => new CustomerListItemViewModel
        {
            Id = c.Id,
            Name = c.Name,
            Email = c.Email,
            MembershipName = c.MembershipType?.Name ?? "",
            DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
        }).ToList();

        return (list, query.ToQueryString());
    }

    // TP3, méthode 2 : Select ne lit que les colonnes affichées
    public async Task<(List<CustomerListItemViewModel> Customers, string Sql)> GetListWithSelectAsync()
    {
        var query = _customers.Query()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent
            });

        return (await query.ToListAsync(), query.ToQueryString());
    }

    public Task<List<Customer>> GetAllAsync() => _customers.Query().OrderBy(c => c.Name).ToListAsync();

    public Task<Customer?> GetWithMembershipAsync(int id) =>
        _customers.Query().Include(c => c.MembershipType).FirstOrDefaultAsync(c => c.Id == id);

    public Task<List<MembershipType>> GetMembershipsAsync() => _memberships.GetAllAsync();

    public async Task CreateAsync(Customer customer)
    {
        await _customers.AddAsync(customer);
        await _unitOfWork.SaveRentalAsync();
    }
}
