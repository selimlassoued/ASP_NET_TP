using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModel;

namespace AspCoreFirstApp.Services;

public interface ICustomerService
{
    Task<(List<CustomerListItemViewModel> Customers, string Sql)> GetListWithIncludeAsync();
    Task<(List<CustomerListItemViewModel> Customers, string Sql)> GetListWithSelectAsync();
    Task<List<Customer>> GetAllAsync();
    Task<Customer?> GetWithMembershipAsync(int id);
    Task<List<MembershipType>> GetMembershipsAsync();
    Task CreateAsync(Customer customer);
}
