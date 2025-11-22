using Medix.API.DataAccess;
using Medix.API.DataAccess.Interfaces.UserManagement;
using Medix.API.Models.Entities;
using Medix.API.Models.Enums;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;

namespace Medix.API.Scripts;

/// <summary>
/// Script để tạo User tự động vào DB với role Manager và Admin
/// Password chung: Abc123@
/// </summary>
public class CreateAdminAndManagerUsers
{
    private readonly MedixContext _context;
    private readonly IUserRepository _userRepository;
    private const string CommonPassword = "Abc123@";

    public CreateAdminAndManagerUsers(MedixContext context, IUserRepository userRepository)
    {
        _context = context;
        _userRepository = userRepository;
    }

    public async Task<Dictionary<string, object>> ExecuteAsync()
    {
        var results = new Dictionary<string, object>();
        var createdUsers = new List<object>();

        try
        {
            // 1. Đảm bảo các role tồn tại
            await EnsureRolesExistAsync();

            // 2. Tạo User Admin
            var adminResult = await CreateUserAsync(
                email: "admin@medix.local",
                fullName: "Quản trị viên hệ thống",
                roleCode: "Admin"
            );
            createdUsers.Add(adminResult);

            // 3. Tạo User Manager
            var managerResult = await CreateUserAsync(
                email: "manager@medix.local",
                fullName: "Quản lý hệ thống",
                roleCode: "Manager"
            );
            createdUsers.Add(managerResult);

            results["success"] = true;
            results["message"] = "Tạo user thành công";
            results["users"] = createdUsers;
            results["commonPassword"] = CommonPassword;

            return results;
        }
        catch (Exception ex)
        {
            results["success"] = false;
            results["message"] = $"Lỗi khi tạo user: {ex.Message}";
            results["error"] = ex.ToString();
            return results;
        }
    }

    private async Task EnsureRolesExistAsync()
    {
        // Đảm bảo role Admin tồn tại
        var adminRole = await _context.RefRoles.FirstOrDefaultAsync(r => r.Code == "Admin");
        if (adminRole == null)
        {
            adminRole = new RefRole
            {
                Code = "Admin",
                DisplayName = "Quản trị viên",
                Description = "Quyền quản trị hệ thống",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            _context.RefRoles.Add(adminRole);
        }

        // Đảm bảo role Manager tồn tại
        var managerRole = await _context.RefRoles.FirstOrDefaultAsync(r => r.Code == "Manager");
        if (managerRole == null)
        {
            managerRole = new RefRole
            {
                Code = "Manager",
                DisplayName = "Quản lý",
                Description = "Quyền quản lý hệ thống",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            _context.RefRoles.Add(managerRole);
        }

        await _context.SaveChangesAsync();
    }

    private async Task<object> CreateUserAsync(string email, string fullName, string roleCode)
    {
        // Kiểm tra user đã tồn tại chưa
        var existingUser = await _userRepository.GetByEmailAsync(email);
        if (existingUser != null)
        {
            // Kiểm tra user đã có role này chưa
            var hasRole = await _context.UserRoles
                .AnyAsync(ur => ur.UserId == existingUser.Id && ur.RoleCode == roleCode);

            if (!hasRole)
            {
                // Thêm role cho user
                var userRole = new UserRole
                {
                    UserId = existingUser.Id,
                    RoleCode = roleCode,
                    CreatedAt = DateTime.UtcNow
                };
                _context.UserRoles.Add(userRole);
                await _context.SaveChangesAsync();
            }

            return new
            {
                status = "Đã tồn tại",
                email = email,
                fullName = fullName,
                role = roleCode,
                userId = existingUser.Id,
                message = "User đã tồn tại, đã đảm bảo role được gán"
            };
        }

        // Tạo user mới
        var newUser = new User
        {
            Id = Guid.NewGuid(),
            UserName = email,
            NormalizedUserName = email.ToUpper(),
            Email = email,
            NormalizedEmail = email.ToUpper(),
			PasswordHash = BCrypt.Net.BCrypt.HashPassword(CommonPassword),
			FullName = fullName,
            EmailConfirmed = true,
            PhoneNumberConfirmed = false,
            Status = 1,
            IsProfileCompleted = false,
            LockoutEnabled = false,
            AccessFailedCount = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _userRepository.CreateAsync(newUser);

        // Gán role cho user
        var newUserRole = new UserRole
        {
            UserId = newUser.Id,
            RoleCode = roleCode,
            CreatedAt = DateTime.UtcNow
        };
        _context.UserRoles.Add(newUserRole);
        await _context.SaveChangesAsync();

        return new
        {
            status = "Đã tạo",
            email = email,
            fullName = fullName,
            role = roleCode,
            userId = newUser.Id,
            message = "Tạo user thành công"
        };
    }
}

