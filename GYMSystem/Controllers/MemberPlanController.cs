using GYMSystem.DAL.DBContexts;
using GYMSystem.DAL.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class MemberPlanController : Controller
{
    private readonly GYMDBContext _context;

    public MemberPlanController(GYMDBContext context)
    {
        _context = context;
    }

    // GET: Memberships listing
    public async Task<IActionResult> Index()
    {
        var memberships = await _context.MemberShips
            .Include(m => m.Member)
            .Include(m => m.Plan)
            .ToListAsync();

        return View(memberships);
    }

    // GET: Create
    public IActionResult Create()
    {
        ViewBag.Members = _context.Members.ToList();
        ViewBag.Plans = _context.Plans.Where(p => p.IsActive).ToList();
        return View();
    }

    // POST: Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MemberShip membership)
    {
        var memberExists = await _context.Members.AnyAsync(m => m.Id == membership.MemberId);

        var plan = await _context.Plans
            .FirstOrDefaultAsync(p => p.Id == membership.PlanId && p.IsActive);

        if (!memberExists || plan == null)
        {
            ModelState.AddModelError("", "Invalid Member or Plan");
            return View(membership);
        }

        var hasActive = await _context.MemberShips.AnyAsync(m =>
            m.MemberId == membership.MemberId &&
            m.EndDate > DateTime.Now);

        if (hasActive)
        {
            ModelState.AddModelError("", "Member already has active membership");
            return View(membership);
        }
        membership.StartDate = DateTime.Now;
        membership.EndDate = DateTime.Now.AddMonths(plan.DurationInDays);

        _context.MemberShips.Add(membership);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // Cancel / Delete membership (active only)
    public async Task<IActionResult> Cancel(int id)
    {
        var membership = await _context.MemberShips.FindAsync(id);

        if (membership == null || membership.EndDate <= DateTime.Now)
            return NotFound();

        _context.MemberShips.Remove(membership);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}