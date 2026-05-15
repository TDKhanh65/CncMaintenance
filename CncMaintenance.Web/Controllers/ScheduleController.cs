namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Models.Schedules;
using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class ScheduleController : Controller
{
    private readonly ScheduleService _scheduleService;
    private readonly LookupService _lookupService;

    public ScheduleController(ScheduleService scheduleService, LookupService lookupService)
    {
        _scheduleService = scheduleService;
        _lookupService = lookupService;
    }

    public IActionResult Index() => View(_scheduleService.GetSchedules());

    public IActionResult Create()
    {
        ViewBag.Machines = _lookupService.GetMachines();
        return View(new MaintenanceScheduleViewModel());
    }

    [HttpPost]
    public IActionResult Create(MaintenanceScheduleViewModel model)
    {
        _scheduleService.Create(model);
        return RedirectToAction("Index");
    }

    public IActionResult Edit(long id)
    {
        var schedule = _scheduleService.GetById(id);
        if (schedule == null) return NotFound();

        ViewBag.Machines = _lookupService.GetMachines();
        return View(schedule);
    }

    [HttpPost]
    public IActionResult Edit(MaintenanceScheduleViewModel model)
    {
        _scheduleService.Update(model);
        return RedirectToAction("Index");
    }

    public IActionResult Delete(long id)
    {
        _scheduleService.Delete(id);
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult CompleteMaintenance(long id)
    {
        _scheduleService.CompleteMaintenance(id);
        return RedirectToAction("Index");
    }
}
