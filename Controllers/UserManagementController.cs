using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementController(UserManager<ApplicationUser> userManager) => _userManager = userManager;

    public async Task<IActionResult> Index() =>
        View(await _userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new UserListItemVm { Email = u.Email!, City = u.City, CustomerId = u.CustomerId })
            .ToListAsync());
}
