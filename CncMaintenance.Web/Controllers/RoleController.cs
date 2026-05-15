namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Models.Users;
using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class RoleController : Controller
{
    private readonly RoleService _roleService;

    public RoleController(RoleService roleService)
    {
        _roleService = roleService;
    }

    public IActionResult Index() => View(_roleService.GetRoles());

    public IActionResult Create()
    {
        return View(PrepareRoleForm(new RoleViewModel()));
    }

    [HttpPost]
    public IActionResult Create(RoleViewModel model)
    {
        _roleService.Create(model);
        return RedirectToAction("Index");
    }

    public IActionResult Edit(long id)
    {
        var role = _roleService.GetById(id);
        return role == null ? NotFound() : View(PrepareRoleForm(role));
    }

    [HttpPost]
    public IActionResult Edit(RoleViewModel model)
    {
        _roleService.Update(model);
        return RedirectToAction("Index");
    }

    public IActionResult Delete(long id)
    {
        _roleService.Delete(id);
        return RedirectToAction("Index");
    }

    private RoleViewModel PrepareRoleForm(RoleViewModel model)
    {
        model.Permissions = _roleService.GetPermissions();
        return model;
    }
}
