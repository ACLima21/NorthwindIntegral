using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers
{
    public class UsStatesController : Controller
    {
        private readonly NorthwindContext _context;

        public UsStatesController(NorthwindContext context)
        {
            _context = context;
        }

        // GET: UsStates
        public async Task<IActionResult> Index()
        {
            return View(await _context.UsStates.ToListAsync());
        }

        // GET: UsStates/Details/5
        public async Task<IActionResult> Details(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usState = await _context.UsStates
                .FirstOrDefaultAsync(m => m.StateId == id);
            if (usState == null)
            {
                return NotFound();
            }

            return View(usState);
        }

        // GET: UsStates/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: UsStates/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("StateName,StateAbbr,StateRegion")] UsState usState)
        {
            if (ModelState.IsValid)
            {
                _context.Add(usState);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(usState);
        }

        // GET: UsStates/Edit/5
        public async Task<IActionResult> Edit(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usState = await _context.UsStates.FindAsync(id);
            if (usState == null)
            {
                return NotFound();
            }
            return View(usState);
        }

        // POST: UsStates/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(short id, [Bind("StateId,StateName,StateAbbr,StateRegion")] UsState usState)
        {
            if (id != usState.StateId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(usState);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!UsStateExists(usState.StateId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(usState);
        }

        // GET: UsStates/Delete/5
        public async Task<IActionResult> Delete(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usState = await _context.UsStates
                .FirstOrDefaultAsync(m => m.StateId == id);
            if (usState == null)
            {
                return NotFound();
            }

            return View(usState);
        }

        // POST: UsStates/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(short id)
        {
            var usState = await _context.UsStates.FindAsync(id);
            if (usState != null)
            {
                _context.UsStates.Remove(usState);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool UsStateExists(short id)
        {
            return _context.UsStates.Any(e => e.StateId == id);
        }
    }
}
