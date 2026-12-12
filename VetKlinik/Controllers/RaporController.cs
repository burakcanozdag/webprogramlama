using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class RaporController : Controller
{
    public IActionResult Ciro() => View();
}
