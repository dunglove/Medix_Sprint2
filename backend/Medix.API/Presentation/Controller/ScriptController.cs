using Medix.API.DataAccess;
using Medix.API.DataAccess.Interfaces.UserManagement;
using Medix.API.Scripts;
using Microsoft.AspNetCore.Mvc;

namespace Medix.API.Presentation.Controller;

/// <summary>
/// Controller để chạy các script tự động tạo dữ liệu
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class ScriptController : ControllerBase
{
    private readonly MedixContext _context;
    private readonly IUserRepository _userRepository;

    public ScriptController(MedixContext context, IUserRepository userRepository)
    {
        _context = context;
        _userRepository = userRepository;
    }

    /// <summary>
    /// Tạo User Admin và Manager tự động
    /// Password chung: Abc123@
    /// </summary>
    [HttpPost("create-admin-manager-users")]
    public async Task<IActionResult> CreateAdminAndManagerUsers()
    {
        try
        {
            var script = new CreateAdminAndManagerUsers(_context, _userRepository);
            var result = await script.ExecuteAsync();
            
            if (result.ContainsKey("success") && (bool)result["success"]!)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                message = $"Lỗi khi thực thi script: {ex.Message}",
                error = ex.ToString()
            });
        }
    }
}

