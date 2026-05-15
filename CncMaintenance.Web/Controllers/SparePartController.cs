namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Models.SpareParts;
using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class SparePartController : Controller
{
    private readonly SparePartService _sparePartService;

    public SparePartController(SparePartService sparePartService)
    {
        _sparePartService = sparePartService;
    }

    public IActionResult Index() => View(_sparePartService.GetSpareParts());

    public IActionResult Create() => View(new SparePartViewModel());

    [HttpPost]
    public IActionResult Create(SparePartViewModel model)
    {
        _sparePartService.Create(model);
        return RedirectToAction("Index");
    }

    public IActionResult Edit(long id)
    {
        var part = _sparePartService.GetById(id);
        return part == null ? NotFound() : View(part);
    }

    [HttpPost]
    public IActionResult Edit(SparePartViewModel model)
    {
        _sparePartService.Update(model);
        return RedirectToAction("Index");
    }

    public IActionResult Delete(long id)
    {
        _sparePartService.Delete(id);
        return RedirectToAction("Index");
    }
}
