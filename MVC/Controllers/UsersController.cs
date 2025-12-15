using APP.Models;
using APP.Services;
using CORE.APP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;
using System.Threading.Tasks;

// Generated from Custom MVC Template.

namespace MVC.Controllers
{
    public class UsersController : Controller
    {
        private readonly IService<UserRequest, UserResponse> _userService;
        private readonly IService<GroupRequest, GroupResponse> _groupService;

        public UsersController(
            IService<UserRequest, UserResponse> userService,
            IService<GroupRequest, GroupResponse> groupService)
        {
            _userService = userService;
            _groupService = groupService;
        }

        private void SetViewData(int? groupId = null)
        {
            var groups = _groupService.List().Select(g => new SelectListItem
            {
                Value = g.Id.ToString(),
                Text = g.Name,
                Selected = g.Id == groupId
            }).ToList();
            ViewData["Groups"] = groups;
        }

        private void SetTempData(string message, string key = "Message")
        {
            TempData[key] = message;
        }

        bool IsOwnAccount(int id)
        {
            return id.ToString() == (User.Claims.SingleOrDefault(claim => claim.Type == "Id")?.Value ?? string.Empty);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Index()
        {
            var list = _userService.List();
            return View(list);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Details(int id)
        {
            var item = _userService.Item(id);
            return View(item);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            SetViewData();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public IActionResult Create(UserRequest user)
        {
            if (ModelState.IsValid)
            {
                var response = _userService.Create(user);
                if (response.IsSuccessful)
                {
                    SetTempData(response.Message);
                    return RedirectToAction(nameof(Details), new { id = response.Id });
                }
                ModelState.AddModelError(string.Empty, response.Message);
            }
            SetViewData(user.GroupId);
            return View(user);
        }

        [Authorize]
        public IActionResult Edit(int id)
        {
            if (!IsOwnAccount(id) && !User.IsInRole("Admin"))
            {
                SetTempData("You are not authorized for this operation!");
                return RedirectToAction(nameof(Index));
            }

            var item = _userService.Edit(id);
            SetViewData(item.GroupId);
            return View(item);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize]
        public IActionResult Edit(UserRequest user)
        {
            if (!IsOwnAccount(user.Id) && !User.IsInRole("Admin"))
            {
                SetTempData("You are not authorized for this operation!");
                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                var response = _userService.Update(user);
                if (response.IsSuccessful)
                {
                    SetTempData(response.Message);
                    return RedirectToAction(nameof(Details), new { id = response.Id });
                }
                ModelState.AddModelError(string.Empty, response.Message);
            }
            SetViewData(user.GroupId);
            return View(user);
        }

        [Authorize]
        public IActionResult Delete(int id)
        {
            if (!IsOwnAccount(id) && !User.IsInRole("Admin"))
            {
                SetTempData("You are not authorized for this operation!");
                return RedirectToAction(nameof(Index));
            }

            var item = _userService.Item(id);
            return View(item);
        }

        [HttpPost, ValidateAntiForgeryToken, ActionName("Delete")]
        [Authorize]
        public IActionResult DeleteConfirmed(int id)
        {
            if (!IsOwnAccount(id) && !User.IsInRole("Admin"))
            {
                SetTempData("You are not authorized for this operation!");
                return RedirectToAction(nameof(Index));
            }

            var response = _userService.Delete(id);
            SetTempData(response.Message);

            if (IsOwnAccount(id))
                return RedirectToAction(nameof(Logout));

            return RedirectToAction(nameof(Index));
        }

        [Route("~/[action]")]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Route("~/[action]")]
        public async Task<IActionResult> Login(UserLoginRequest request)
        {
            if (ModelState.IsValid)
            {
                var userService = _userService as UserService;
                var response = await userService.Login(request);
                if (response.IsSuccessful)
                    return RedirectToAction("Index", "Home");
                ModelState.AddModelError(string.Empty, response.Message);
            }
            return View();
        }

        [Route("~/[action]")]
        public async Task<IActionResult> Logout()
        {
            var userService = _userService as UserService;
            await userService.Logout();
            return RedirectToAction(nameof(Login));
        }

        [Route("~/[action]")]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return RedirectToAction(nameof(RegisterUser));
        }

        [Route("~/RegisterUser")]
        [AllowAnonymous]
        public IActionResult RegisterUser()
        {
            ViewBag.RoleType = "User";
            ViewBag.FormAction = "RegisterUser";
            return View("Register");
        }

        [HttpPost, ValidateAntiForgeryToken, Route("~/RegisterUser")]
        [AllowAnonymous]
        public async Task<IActionResult> RegisterUserPost(UserRegisterRequest request)
        {
            ViewBag.RoleType = "User";
            ViewBag.FormAction = "RegisterUser";
            if (ModelState.IsValid)
            {
                var userService = _userService as UserService;
                var response = userService.RegisterUser(request);
                if (response.IsSuccessful)
                {
                    // Auto login newly registered user
                    await userService.Login(new UserLoginRequest { UserName = request.UserName, Password = request.Password });
                    return RedirectToAction("Index", "Home");
                }
                ModelState.AddModelError(string.Empty, response.Message);
            }
            return View("Register", request);
        }

        [Route("~/RegisterAdmin")]
        [AllowAnonymous]
        public IActionResult RegisterAdmin()
        {
            ViewBag.RoleType = "Admin";
            ViewBag.FormAction = "RegisterAdmin";
            return View("Register");
        }

        [HttpPost, ValidateAntiForgeryToken, Route("~/RegisterAdmin")]
        [AllowAnonymous]
        public async Task<IActionResult> RegisterAdminPost(UserRegisterRequest request)
        {
            ViewBag.RoleType = "Admin";
            ViewBag.FormAction = "RegisterAdmin";
            if (ModelState.IsValid)
            {
                var userService = _userService as UserService;
                var response = userService.RegisterAdmin(request);
                if (response.IsSuccessful)
                {
                    await userService.Login(new UserLoginRequest { UserName = request.UserName, Password = request.Password });
                    return RedirectToAction("Index", "Home");
                }
                ModelState.AddModelError(string.Empty, response.Message);
            }
            return View("Register", request);
        }
    }
}

