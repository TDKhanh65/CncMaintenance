namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Models.Users;
using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class AccountController : Controller
{
    private readonly UserService _userService;

    public AccountController(UserService userService)
    {
        _userService = userService;
    }

    public IActionResult Login()
    {
        if (HttpContext.Session.GetString("FullName") != null)
        {
            return RedirectToAction("Index", "Home");
        }

        return View();
    }

    [HttpPost]
    public IActionResult Login(LoginViewModel model)
    {
        var user = _userService.Login(model.Username, model.Password);
        if (user == null)
        {
            ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không đúng.";
            return View(model);
        }

        HttpContext.Session.SetString("Username", user.Username);
        HttpContext.Session.SetString("FullName", user.FullName);
        HttpContext.Session.SetString("RoleName", user.RoleName);
        HttpContext.Session.SetInt32("RoleId", (int)user.RoleId);
        var permissions = _userService.GetPermissionCodes(user.RoleId);
        HttpContext.Session.SetString("Permissions", string.Join("|", permissions));

        if (permissions.Contains("DASHBOARD_VIEW"))
        {
            return RedirectToAction("Index", "Home");
        }

        if (permissions.Contains("SCHEDULE_VIEW"))
        {
            return RedirectToAction("Index", "Schedule");
        }

        return RedirectToAction("AccessDenied", "Home");
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}
