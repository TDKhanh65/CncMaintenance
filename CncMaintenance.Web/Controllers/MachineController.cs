namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Models;
using CncMaintenance.Web.Models.Machine;
using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class MachineController : Controller
{
    private readonly MachineService _machineService;

    public MachineController(MachineService machineService)
    {
        _machineService = machineService;
    }

    public IActionResult Index()
    {
        var machines = _machineService.GetMachines();
        return View(machines);
    }

    public IActionResult Create()
    {
        ViewBag.MachineTypes = _machineService.GetMachineTypes();
        return View();
    }

    [HttpPost]
    public IActionResult Create(MachineViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.MachineTypes = _machineService.GetMachineTypes();
            return View(model);
        }

        _machineService.CreateMachine(model);
        return RedirectToAction("Index");
    }

    public IActionResult Edit(long id)
    {
        var machine = _machineService.GetMachineById(id);
        if (machine == null) return NotFound();

        ViewBag.MachineTypes = _machineService.GetMachineTypes();
        return View(machine);
    }

    [HttpPost]
    public IActionResult Edit(MachineViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.MachineTypes = _machineService.GetMachineTypes();
            return View(model);
        }

        _machineService.UpdateMachine(model);
        return RedirectToAction("Index");
    }

    public IActionResult Delete(long id)
    {
        _machineService.DeleteMachine(id);
        return RedirectToAction("Index");
    }
}
