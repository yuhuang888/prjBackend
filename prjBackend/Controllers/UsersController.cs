using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.UserDto;
using prjBackend.Services;


namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly UserServices _userServices;
        private readonly AppDbContext _db;

        public UsersController(AppDbContext db, UserServices userServices)
        {
            _db = db;
            _userServices = userServices;
        }

        // 登入
        // api/Users/login
        [HttpPost("login")]
        public IActionResult Login(LoginDto param)
        {
            var result = _userServices.Login(param);

            if (result == null)
            {
                return NotFound("帳號或密碼錯誤");
            }

            return Ok(result);
        }

        
        // 新增會員（註冊）：POST /api/Users
        [HttpPost]
        public async Task<IActionResult> Create(UserDto param)
        {
            var user = _userServices.Create(param);

            _db.Users.Add(user);

            await _db.SaveChangesAsync();

            return Ok("會員註冊成功");
        }

        // 查詢全部會員：GET /api/Users
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _db.Users.AsNoTracking()
                .OrderBy(u => u.Id)
                .Select(u => new { u.Id, u.Email, u.Name, u.Phone })
                .ToListAsync();

            return Ok(users);
        }

        // 查詢單一會員：GET /api/Users/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var user = await _db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return NotFound(new { message = "找不到會員" });
            }

            return Ok(ToResponse(user));
        }


        // 修改會員：PUT /api/Users/1（送出完整四個欄位）
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UserDto param)
        {
            var user = await _db.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "找不到會員" });
            }

            user.Email = param.Email;
            user.Password = param.Password;
            user.Name = param.Name;
            user.Phone = param.Phone;

            await _db.SaveChangesAsync();
            return Ok(ToResponse(user));
        }
        private static object ToResponse(User user)
        {
            return new { user.Id, user.Email, user.Name, user.Phone };
        }
    }
}
