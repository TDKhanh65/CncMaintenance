namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Models.Maintenance;
using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class MaintenanceController : Controller
{
    private readonly MaintenanceService _maintenanceService;
    private readonly LookupService _lookupService;

    public MaintenanceController(MaintenanceService maintenanceService, LookupService lookupService)
    {
        _maintenanceService = maintenanceService;
        _lookupService = lookupService;
    }

    public IActionResult Index()
    {
        return View(_maintenanceService.GetLogs());
    }

    public IActionResult Details(long id)
    {
        var log = _maintenanceService.GetLogById(id);
        if (log == null) return NotFound();

        ViewBag.Details = _maintenanceService.GetDetails(id);
        return View(log);
    }

    public IActionResult Create()
    {
        LoadLookups();
        return View(new MaintenanceLogViewModel { LogType = 1 });
    }

    [HttpPost]
    public IActionResult Create(MaintenanceLogViewModel model)
    {
        _maintenanceService.Create(model);
        return RedirectToAction("Index");
    }

    public IActionResult AddPart(long id)
    {
        ViewBag.Parts = _lookupService.GetSpareParts();
        return View(new AddPartToLogViewModel { MaintenanceLogId = id, Quantity = 1 });
    }

    [HttpPost]
    public IActionResult AddPart(AddPartToLogViewModel model)
    {
        _maintenanceService.AddPart(model);
        return RedirectToAction("Details", new { id = model.MaintenanceLogId });
    }

    public IActionResult Complete(long id)
    {
        var log = _maintenanceService.GetLogById(id);
        if (log == null) return NotFound();

        return View(new CompleteMaintenanceLogViewModel
        {
            MaintenanceLogId = id,
            LaborCost = log.LaborCost,
            SolutionDescription = log.SolutionDescription ?? ""
        });
    }

    [HttpPost]
    public IActionResult Complete(CompleteMaintenanceLogViewModel model)
    {
        _maintenanceService.Complete(model);
        return RedirectToAction("Details", new { id = model.MaintenanceLogId });
    }

    public IActionResult Delete(long id)
    {
        _maintenanceService.Delete(id);
        return RedirectToAction("Index");
    }

    private void LoadLookups()
    {
        ViewBag.Machines = _lookupService.GetMachines();
        ViewBag.Technicians = _lookupService.GetTechnicians();
    }
}
