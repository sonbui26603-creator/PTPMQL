using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using DemoMVC.Models;
using Microsoft.AspNetCore.Authorization;
using DemoMVC.Services.Permissions;

namespace DemoMVC.Controllers;

public class HomeController : Controller
{
    [Authorize(Policy = PermissionPolicies.HomeIndex)]
    public IActionResult Index()
    {
        return View();
    }

    [Authorize(Policy = PermissionPolicies.HomePrivacy)]
    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [AllowAnonymous]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
