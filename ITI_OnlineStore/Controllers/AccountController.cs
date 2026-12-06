    using FinalProject.Models;
    using FinalProject.ViewModels;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;


/*
 register
 login
 logout
 accessDenied
 
 */

    namespace FinalProject.Controllers
    {
        public class AccountController : Controller
        {
            private readonly UserManager<ApplicationUser> _userManager;
            private readonly SignInManager<ApplicationUser> _signInManager;


            // Depedency injection
            public AccountController(
                UserManager<ApplicationUser> userManager,
                SignInManager<ApplicationUser> signInManager)
            {
                _userManager = userManager;
                _signInManager = signInManager;
            }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        // يعني بتتأكد إن الـ request جاي من الـ form بتاع تطبيقنا ومش request مزور من موقع تاني.
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError(string.Empty, "هذا البريد الإلكتروني مسجل بالفعل.");
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(user, "Customer");
                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);
                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError(string.Empty, ArabicIdentityError(error.Code));
                    return View(model);
                }

                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, ArabicIdentityError(error.Code));

            return View(model);
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            // Suspended accounts cannot log in. The password is checked first so the
            // "suspended" message is only shown to someone who knows the password.
            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null && existingUser.IsSuspended)
            {
                var check = await _signInManager.CheckPasswordSignInAsync(existingUser, model.Password, lockoutOnFailure: false);
                ModelState.AddModelError(string.Empty, check.Succeeded
                    ? "تم إيقاف حسابك. يرجى التواصل مع الإدارة."
                    : "بيانات تسجيل الدخول غير صحيحة.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "بيانات تسجيل الدخول غير صحيحة.");
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private static string ArabicIdentityError(string code) => code switch
        {
            "DuplicateUserName" => "اسم المستخدم مستخدم بالفعل.",
            "DuplicateEmail" => "البريد الإلكتروني مسجل بالفعل.",
            "InvalidUserName" => "اسم المستخدم غير صالح.",
            "InvalidEmail" => "عنوان البريد الإلكتروني غير صالح.",
            "PasswordTooShort" => "كلمة المرور قصيرة جدًا.",
            "PasswordRequiresNonAlphanumeric" => "يجب أن تحتوي كلمة المرور على رمز خاص.",
            "PasswordRequiresDigit" => "يجب أن تحتوي كلمة المرور على رقم.",
            "PasswordRequiresLower" => "يجب أن تحتوي كلمة المرور على حرف صغير.",
            "PasswordRequiresUpper" => "يجب أن تحتوي كلمة المرور على حرف كبير.",
            "PasswordRequiresUniqueChars" => "يجب أن تحتوي كلمة المرور على عدد أكبر من الأحرف المختلفة.",
            _ => "تعذر إنشاء الحساب. يرجى مراجعة البيانات والمحاولة مرة أخرى."
        };
    }
}
