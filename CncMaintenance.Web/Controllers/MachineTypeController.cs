namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Models.Machine;
using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class MachineTypeController : Controller
{
    private readonly MachineTypeService _machineTypeService;

    public MachineTypeController(MachineTypeService machineTypeService)
    {
        _machineTypeService = machineTypeService;
    }

    public IActionResult Index() => View(_machineTypeService.GetTypes());

    public IActionResult Create() => View(new MachineTypeViewModel());

    [HttpPost]
    public IActionResult Create(MachineTypeViewModel model)
    {
        _machineTypeService.Create(model);
        return RedirectToAction("Index");
    }

    public IActionResult Edit(long id)
    {
        var type = _machineTypeService.GetById(id);
        return type == null ? NotFound() : View(type);
    }

    [HttpPost]
    public IActionResult Edit(MachineTypeViewModel model)
    {
        _machineTypeService.Update(model);
        return RedirectToAction("Index");
    }

    public IActionResult Delete(long id)
    {
        _machineTypeService.Delete(id);
        return RedirectToAction("Index");
    }
}
