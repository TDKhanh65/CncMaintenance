namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Models.Users;
using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class UserController : Controller
{
    private readonly UserService _userService;
    private readonly LookupService _lookupService;

    public UserController(UserService userService, LookupService lookupService)
    {
        _userService = userService;
        _lookupService = lookupService;
    }

    public IActionResult Index() => View(_userService.GetUsers());

    public IActionResult Create()
    {
        ViewBag.Roles = _lookupService.GetRoles();
        return View(new UserViewModel());
    }

    [HttpPost]
    public IActionResult Create(UserViewModel model)
    {
        _userService.Create(model);
        return RedirectToAction("Index");
    }

    public IActionResult Edit(long id)
    {
        var user = _userService.GetById(id);
        if (user == null) return NotFound();

        user.PasswordHash = "";
        ViewBag.Roles = _lookupService.GetRoles();
        return View(user);
    }

    [HttpPost]
    public IActionResult Edit(UserViewModel model)
    {
        _userService.Update(model);
        return RedirectToAction("Index");
    }

    public IActionResult Delete(long id)
    {
        _userService.Delete(id);
        return RedirectToAction("Index");
    }
}
