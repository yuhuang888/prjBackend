
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BranchesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public BranchesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/branches
        [HttpGet]
        public async Task<IActionResult> GetBranches()
        {
            var branches = await _context.Branches
                .AsNoTracking()
                .ToListAsync();

            return Ok(branches);
        }

        // POST: api/branches
        [HttpPost]
        public async Task<IActionResult> CreateBranch([FromBody] Branch branch)
        {
            _context.Branches.Add(branch);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetBranches),
                new { id = branch.Id },
                branch
            );
        }

        // PUT: api/branches/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateBranch(
            int id,
            [FromBody] Branch updatedBranch)
        {
            var branch = await _context.Branches.FindAsync(id);

            if (branch == null)
            {
                return NotFound(new { message = "找不到這個分店" });
            }

            branch.Name = updatedBranch.Name;
            branch.Address = updatedBranch.Address;
            branch.Phone = updatedBranch.Phone;
            branch.GoogleMap = updatedBranch.GoogleMap;
            branch.Detail = updatedBranch.Detail;

            await _context.SaveChangesAsync();

            return Ok(branch);
        }

        // DELETE: api/branches/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBranch(int id)
        {
            var branch = await _context.Branches.FindAsync(id);

            if (branch == null)
            {
                return NotFound(new { message = "找不到這個分店" });
            }

            _context.Branches.Remove(branch);

            await _context.SaveChangesAsync();

            return Ok(new { message = "分店刪除成功" });
        }



    }
}
