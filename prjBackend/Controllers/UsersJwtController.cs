using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.UserDto;
using prjBackend.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersJwtController : ControllerBase
    {
        private readonly UserJwtServices _userJwtServices;
        private readonly AppDbContext _db;

        public UsersJwtController(AppDbContext db, UserJwtServices userJwtServices)
        {
            _db = db;
            _userJwtServices = userJwtServices;
        }

        // 登入
        // api/Users/login
        [HttpPost("login")]
        public IActionResult Login(LoginDto param)
        {
            var result = _userJwtServices.Login(param);

            if (result == null)
                return NotFound("帳號或密碼錯誤");

            return Ok(result);
        }

        
        // 新增會員（註冊）：POST /api/Users
        [HttpPost]
        public async Task<IActionResult> Create(UserDto param)
        {
            var user = await _userJwtServices.Create(param);

            return Ok("會員註冊成功");
        }


        // 查詢單一會員：GET /api/Users/1
        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {           
            var user = await _userJwtServices.GetUser(id);

            if (user == null)
            {
                return NotFound(new { message = "找不到會員" });
            }

            return Ok(user);
        }


        // 修改會員：PUT /api/Users/1（送出完整四個欄位）
        [Authorize]
        [HttpPut("Edit")]
        public async Task<IActionResult> Edit(UserDto param)
        {
            var user = await _userJwtServices.Edit(param);

            return Ok("會員資料修改成功");
        }

        // 登出
        [HttpPost("logout")]
        public IActionResult Logout([FromServices] JwtServices jwt)
        {
            var jwtid = User.FindFirst("jid")!.Value;
            jwt.Revoke(jwtid);
            return NoContent();
        }
    }
}
