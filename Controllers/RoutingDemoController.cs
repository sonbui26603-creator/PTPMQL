using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using DemoMVC.Services.Permissions;

namespace DemoMVC.Controllers;

[Route("demo-routing")]
public class RoutingDemoController : Controller
{
    [HttpGet("")]
    [Authorize(Policy = PermissionPolicies.RoutingDemoIndex)]
    public IActionResult Index()
    {
        return Content("Route demo: GET /demo-routing");
    }

    [HttpGet("san-pham/{id:int}")]
    [Authorize(Policy = PermissionPolicies.RoutingDemoProduct)]
    public IActionResult Product(int id)
    {
        return Content($"Mã sản phẩm: {id}");
    }

    [HttpGet("tim-kiem")]
    [Authorize(Policy = PermissionPolicies.RoutingDemoSearch)]
    public IActionResult Search([FromQuery] string? keyword)
    {
        return Content($"Từ khóa: {keyword ?? "(trống)"}");
    }
}
