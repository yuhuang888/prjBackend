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
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("member-auth")]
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
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("member-auth")]
        [HttpPost]
        public async Task<IActionResult> Create(UserDto param)
        {
            if (!MemberPasswords.IsValid(param.Password)) return BadRequest(MemberPasswords.Error);
            var user = await _userServices.Create(param);

            return Ok("會員註冊成功");
        }


        // 查詢單一會員：GET /api/Users/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var user = await _userServices.GetById(id);

            if (user == null)
            {
                return NotFound(new { message = "找不到會員" });
            }

            return Ok(user);
        }


        // 修改會員：PUT /api/Users/1（送出完整四個欄位）
        [Microsoft.AspNetCore.Authorization.Authorize]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Edit(int id, UserDto param)
        {
            if (User.FindFirst("Uid")?.Value != id.ToString()) return Forbid();
            var user = await _userServices.Edit(id, param);

            return Ok("會員資料修改成功");
        }
    }
}
