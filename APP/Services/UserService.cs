using APP.Domain;
using APP.Models;
using CORE.APP.Models;
using CORE.APP.Services;
using CORE.APP.Services.Authentication.MVC;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace APP.Services
{
    public class UserService : Service<User>, IService<UserRequest, UserResponse>
    {
        private readonly ICookieAuthService _cookieAuthService;

        public UserService(DbContext db, ICookieAuthService cookieAuthService) : base(db)
        {
            _cookieAuthService = cookieAuthService;
        }

        protected override IQueryable<User> Query(bool isNoTracking = true)
        {
            return base.Query(isNoTracking)
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .Include(u => u.Group)
                .OrderByDescending(u => u.IsActive)
                .ThenBy(u => u.RegistrationDate)
                .ThenBy(u => u.UserName);
        }

        public List<UserResponse> List()
        {
            return Query()
                .Select(u => new UserResponse
                {
                    Guid = u.Guid,
                    Id = u.Id,
                    UserName = u.UserName,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Gender = u.Gender,
                    BirthDate = u.BirthDate,
                    RegistrationDate = u.RegistrationDate,
                    Score = u.Score,
                    IsActive = u.IsActive,
                    Address = u.Address,
                    BirthDateF = u.BirthDate.HasValue ? u.BirthDate.Value.ToString("MM/dd/yyyy") : string.Empty,
                    RegistrationDateF = u.RegistrationDate.ToString("MM/dd/yyyy"),
                    GroupName = u.Group != null ? u.Group.Name : string.Empty,
                    Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
                }).ToList();
        }

        public UserResponse Item(int id)
        {
            var entity = Query().SingleOrDefault(u => u.Id == id);
            if (entity is null)
                return null;

            return new UserResponse
            {
                Guid = entity.Guid,
                Id = entity.Id,
                UserName = entity.UserName,
                FirstName = entity.FirstName,
                LastName = entity.LastName,
                Gender = entity.Gender,
                BirthDate = entity.BirthDate,
                RegistrationDate = entity.RegistrationDate,
                Score = entity.Score,
                IsActive = entity.IsActive,
                Address = entity.Address,
                BirthDateF = entity.BirthDate.HasValue ? entity.BirthDate.Value.ToShortDateString() : string.Empty,
                RegistrationDateF = entity.RegistrationDate.ToShortDateString(),
                GroupName = entity.Group != null ? entity.Group.Name : string.Empty,
                Roles = entity.UserRoles.Select(ur => ur.Role.Name).ToList()
            };
        }

        public UserRequest Edit(int id)
        {
            var entity = Query().SingleOrDefault(u => u.Id == id);
            if (entity is null)
                return null;

            return new UserRequest
            {
                Id = entity.Id,
                UserName = entity.UserName,
                Password = entity.Password,
                FirstName = entity.FirstName,
                LastName = entity.LastName,
                Gender = entity.Gender,
                BirthDate = entity.BirthDate,
                Score = entity.Score,
                IsActive = entity.IsActive,
                Address = entity.Address,
                CountryId = entity.CountryId,
                CityId = entity.CityId,
                GroupId = entity.GroupId,
                RoleIds = entity.RoleIds
            };
        }

        public CommandResponse Create(UserRequest request)
        {
            if (Query().Any(u => u.UserName == request.UserName.Trim() && u.IsActive == request.IsActive))
                return Error("Active user with the same username already exists!");

            var entity = new User
            {
                UserName = request.UserName.Trim(),
                Password = request.Password,
                FirstName = request.FirstName?.Trim(),
                LastName = request.LastName?.Trim(),
                Gender = request.Gender,
                BirthDate = request.BirthDate,
                RegistrationDate = System.DateTime.UtcNow,
                Score = request.Score,
                IsActive = request.IsActive,
                Address = request.Address?.Trim(),
                CountryId = request.CountryId,
                CityId = request.CityId,
                GroupId = request.GroupId,
                RoleIds = request.RoleIds
            };

            Create(entity);
            return Success("User created successfully.", entity.Id);
        }

        public CommandResponse Update(UserRequest request)
        {
            if (Query().Any(u => u.Id != request.Id && u.UserName == request.UserName.Trim() && u.IsActive == request.IsActive))
                return Error("Active user with the same username already exists!");

            var entity = Query(false).SingleOrDefault(u => u.Id == request.Id);
            if (entity is null)
                return Error("User not found!");

            entity.UserName = request.UserName.Trim();
            if (!string.IsNullOrWhiteSpace(request.Password))
                entity.Password = request.Password;

            entity.FirstName = request.FirstName?.Trim();
            entity.LastName = request.LastName?.Trim();
            entity.Gender = request.Gender;
            entity.BirthDate = request.BirthDate;
            entity.Score = request.Score;
            entity.IsActive = request.IsActive;
            entity.Address = request.Address?.Trim();
            entity.CountryId = request.CountryId;
            entity.CityId = request.CityId;
            entity.GroupId = request.GroupId;
            entity.RoleIds = request.RoleIds ?? entity.RoleIds;

            Update(entity);
            return Success("User updated successfully.", entity.Id);
        }

        public CommandResponse Delete(int id)
        {
            var userRoles = _db.Set<UserRole>().Where(ur => ur.UserId == id);
            _db.Set<UserRole>().RemoveRange(userRoles);

            var entity = Query(false).SingleOrDefault(u => u.Id == id);
            if (entity is null)
                return Error("User not found!");

            Delete(entity);
            return Success("User deleted successfully.", entity.Id);
        }

        // Authentication:
        public async Task<CommandResponse> Login(UserLoginRequest request)
        {
            var entity = Query().SingleOrDefault(
                u => u.UserName == request.UserName
                  && u.Password == request.Password
                  && u.IsActive);

            if (entity is null)
                return Error("Invalid user name or password!");

            await _cookieAuthService.SignIn(
                entity.Id,
                entity.UserName,
                entity.UserRoles.Select(ur => ur.Role.Name).ToArray());

            return Success("User logged in successfully.", entity.Id);
        }

        public async Task Logout()
        {
            await _cookieAuthService.SignOut();
        }

        CommandResponse RegisterWithRole(UserRegisterRequest request, string roleName)
        {
            var roleSet = _db.Set<Role>();
            var roleEntity = roleSet.SingleOrDefault(r => r.Name == roleName);
            if (roleEntity is null)
            {
                roleEntity = new Role { Name = roleName };
                roleSet.Add(roleEntity);
                _db.SaveChanges();
            }

            return Create(new UserRequest
            {
                UserName = request.UserName,
                Password = request.Password,
                IsActive = true,
                RoleIds = new List<int> { roleEntity.Id }
            });
        }

        public CommandResponse RegisterUser(UserRegisterRequest request) => RegisterWithRole(request, "User");

        public CommandResponse RegisterAdmin(UserRegisterRequest request) => RegisterWithRole(request, "Admin");
    }
}

