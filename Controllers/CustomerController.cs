using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class CustomerController : Controller
{
    private readonly ICustomerService _customers;

    public CustomerController(ICustomerService customers) => _customers = customers;

    public async Task<IActionResult> Index(string mode = "include")
    {
        var (model, sql) = mode == "select"
            ? await _customers.GetListWithSelectAsync()
            : await _customers.GetListWithIncludeAsync();

        ViewBag.Mode = mode;
        ViewBag.Sql = sql;
        return View(model);
    }

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            await LoadMembershipsAsync();
            return View(c);
        }

        await _customers.CreateAsync(c);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync()
    {
        ViewBag.Memberships = (await _customers.GetMembershipsAsync())
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
