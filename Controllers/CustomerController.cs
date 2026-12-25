using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;

    public CustomerController(RentalDbContext db) => _db = db;

    public async Task<IActionResult> Index(string mode = "include")
    {
        List<CustomerListItemViewModel> model;
        string sql;

        if (mode == "select")
        {

            var query = _db.Customers
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItemViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                });

            sql = query.ToQueryString();      
            model = await query.ToListAsync();
        }
        else
        {
            var query = _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            sql = query.ToQueryString();
            var customers = await query.ToListAsync();

            model = customers.Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType?.Name ?? "",
                DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
            }).ToList();
        }

        ViewBag.Mode = mode;
        ViewBag.Sql = sql;
        return View(model);
    }

    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            LoadMemberships();  
            return View(c);
        }

        _db.Customers.Add(c);
        _db.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
