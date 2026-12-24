using AutoMapper;
using ManejoDePresupuestos.Models;
using ManejoDePresupuestos.Servicios;
using ManejoDePresupuestos.Utilidades;
using ManejoDePresupuestos.Utilidades.Administracion_DTOs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Newtonsoft.Json.Linq;
using System.Security.Claims;

namespace ManejoDePresupuestos.Controllers
{
    [Authorize]
    public class RegistroController : Controller
    {
        private readonly UserManager<NewIdentityUser> userManager;
        private readonly ApplicationDbContext context;
        private readonly SignInManager<NewIdentityUser> signInManager;

        public IGetUserInfo GetUserInfo { get; set; }
        private readonly IMapper mapper;
        private readonly IServicioEmail servicioEmail;

        public RegistroController(UserManager<NewIdentityUser> userManager,
            ApplicationDbContext context,
            SignInManager<NewIdentityUser> signInManager,
            IGetUserInfo getUserInfo,
            IMapper mapper,
            IServicioEmail servicioEmail
            )
        {
            this.userManager = userManager;
            this.context = context;
            this.signInManager = signInManager;
            GetUserInfo = getUserInfo;
            this.mapper = mapper;
            this.servicioEmail = servicioEmail;
        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Sign_Up()
        {

            return View();
        }


        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Sign_Up(InfoUser credentials)
        {

            if (!ModelState.IsValid)
            {
                return View(credentials);
            }
            var User = new NewIdentityUser { UserName = credentials.Email, Email = credentials.Email, LockoutEnabled = true };
            var result = await userManager.CreateAsync(User, credentials.Password);
            if (result.Succeeded)
            {
                var roleResult = await userManager.AddToRoleAsync(User, "User");
                var claimResult = await userManager.AddClaimAsync(User, new Claim(ClaimTypes.Role, "User"));
                if (!roleResult.Succeeded || !claimResult.Succeeded)
                {
                    throw new InvalidOperationException("No se pudo asignar el acceso inicial a la cuenta.");
                }

                var code = await userManager.GenerateEmailConfirmationTokenAsync(User);
                var urlRetorno = Url.Action("ConfirmarEmail", "Registro", new { IdUser = User.Id, code = code }, protocol: HttpContext.Request.Scheme);
                await servicioEmail.ConfirmarCuenta(credentials.Email, urlRetorno);
                return View("GraciasPorCrearCuenta");
            }

            if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                return View("GraciasPorCrearCuenta");
            }

            ValidarErrores(result);
            return View(credentials);

        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult GraciasPorCrearCuenta()
        {
            return View();
        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult LogIn(string ReturnUrl = null)
        {
            ViewData["ReturnUrl"] = ReturnUrl;
            ReturnUrl = ReturnUrl ?? Url.Content("~/");
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> LogIn(LoginAuth credentials, string ReturnUrl = null)
        {
            ViewData["ReturnUrl"] = ReturnUrl;
            ReturnUrl = ReturnUrl ?? Url.Content("~/");
            if (!ModelState.IsValid)
            {
                return View(credentials);
            }
            var user = await userManager.FindByEmailAsync(credentials.Email);
            if (user is not null && !user.LockoutEnabled)
            {
                var enabledLockout = await userManager.SetLockoutEnabledAsync(user, true);
                if (!enabledLockout.Succeeded)
                {
                    throw new InvalidOperationException("No se pudo habilitar el bloqueo de inicio de sesión para la cuenta.");
                }
            }

            var result = await signInManager.PasswordSignInAsync(credentials.Email, credentials.Password, credentials.RememberMe,
                                                               lockoutOnFailure: true);
            if (result.Succeeded)
            {
                return LocalRedirect(ReturnUrl);
            }

            ModelState.AddModelError(string.Empty, "El correo o la contraseña no son válidos, o la cuenta no está disponible.");
            return View(credentials);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> LogOut()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<ActionResult> CompletarPerfil()
        {
            var IdUser = await GetUserInfo.GetId();
            var User = await userManager.FindByIdAsync(IdUser);
            if (User == null)
            {
                return View("ErrorGenerico");
            }

            var modelo = mapper.Map<PutUsersDTO>(User);
            if (modelo.Country == null)
            {
                modelo.Country = "";
            }
            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CompletarPerfil(PutUsersDTO putUsersDTO)
        {
            if (!ModelState.IsValid)
            {
                return View(putUsersDTO);
            }
            var IdUser = await GetUserInfo.GetId();
            var User = await userManager.FindByIdAsync(IdUser);

            if (User == null)
            {
                return View("ErrorGenerico");
            }
            //Si el DNI en la base de datos es diferente de  NULL entonces significa que el usuario ya había ingresado datos personales anteriormente
            // Si el DNI es igual a NULL significa que es la primera vez rellenando los campos de datos personales
            if (User.Dni != null)
            {
                //Si es el mismo DNI entonces el usuario se actualiza sin problemas
                if (User.Dni == putUsersDTO.Dni)
                {
                    User = mapper.Map(putUsersDTO, User);
                    await context.SaveChangesAsync();
                    return RedirectToAction("Index", "Home");
                }

                //Sino es el mismo entonces se busca en la base de datos para saber que no haya otro usuario con ese nuevo DNI
                bool DniYaExisteCuandoUsuarioViejoLlenaDatos = await YaExisteDNIEnBaseDeDatos(putUsersDTO);
                if (DniYaExisteCuandoUsuarioViejoLlenaDatos)
                {
                    return View(putUsersDTO);
                }
            }
            //Así sea la primera vez que se completa los datos del perfil, se debe buscar en la base de datos que no exista otro usuario con el mismo DNI
            bool DniYaExisteCuandoUsuarioNuevoLlenaDatos = await YaExisteDNIEnBaseDeDatos(putUsersDTO);
            if (DniYaExisteCuandoUsuarioNuevoLlenaDatos)
            {
                return View(putUsersDTO);
            }
            //Se insertan los campos que nos mandaron
            User = mapper.Map(putUsersDTO, User);
            await context.SaveChangesAsync();
            return RedirectToAction("Index", "Home");
        }
        private async Task<bool> YaExisteDNIEnBaseDeDatos(PutUsersDTO putUsersDTO)
        {
            var ExistsDNI = await userManager.Users.AnyAsync(x => x.Dni == putUsersDTO.Dni);
            if (ExistsDNI)
            {
                ModelState.AddModelError(nameof(putUsersDTO.Dni), "El DNI no es válido");
                return true;
            }
            return false;
        }

        [AllowAnonymous]
        [HttpGet]
        public ActionResult OlvidoContraseña()
        {
            return View();
        }
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> OlvidoContraseña(ForgetPassword emailDTO)
        {
            if (!ModelState.IsValid)
            {
                return View(emailDTO);
            }
            var usuario = await userManager.FindByEmailAsync(emailDTO.Email);
            if (usuario is not null)
            {
                var codigo = await userManager.GeneratePasswordResetTokenAsync(usuario);
                var urlRetorno = Url.Action("ResetearContraseña", "Registro", new { code = codigo }, protocol: HttpContext.Request.Scheme);
                await servicioEmail.RecuperarContraseña(emailDTO.Email, urlRetorno);
            }

            return View("EnvioCorreoOlvidoContraseña");


        }
        [AllowAnonymous]
        [HttpGet]
        public ActionResult ResetearContraseña([FromQuery] string code)
        {
            ViewBag.Code = code;
            return View();
        }


        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ResetearContraseña(ResetPassword resetPassword)
        {
            if (!ModelState.IsValid)
            {
                return View(resetPassword);
            }
            var usuario = await userManager.FindByEmailAsync(resetPassword.Email);
            if (usuario is null)
            {
                ModelState.AddModelError(string.Empty, "No se pudo restablecer la contraseña. Verifique el enlace y la nueva contraseña.");
                return View(resetPassword);
            }

            var resultado = await userManager.ResetPasswordAsync(usuario, resetPassword.Code, resetPassword.NewPassword);
            if (resultado.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "No se pudo restablecer la contraseña. Verifique el enlace y la nueva contraseña.");
            return View(resetPassword);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmarEmail([FromQuery] string IdUser, [FromQuery] string code)
        {

            if (IdUser == null || code == null)
            {
                return View("ErrorGenerico");
            }

            var usuario = await userManager.FindByIdAsync(IdUser);
            if (usuario == null)
            {
                return View("ErrorGenerico"); ;
            }

            var resultado = await userManager.ConfirmEmailAsync(usuario, code);
            ValidarErrores(resultado);
            return resultado.Succeeded ? View() : View("ErrorGenerico");
        }

        [HttpGet]
        public ActionResult CambiarContraseña()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CambiarContraseña(ChangePassword changePassword)
        {
            if (!ModelState.IsValid)
            {
                return View(changePassword);
            }
            var IdUser = await GetUserInfo.GetId();
            var usuario = await userManager.FindByIdAsync(IdUser);
            if (usuario == null)
            {
                return View("ErrorGenerico");
            }

            var resultado = await userManager.ChangePasswordAsync(usuario, changePassword.CurrentPassword, changePassword.NewPassword);

            if (resultado.Succeeded)
            {
                var claims = await userManager.GetClaimsAsync(usuario);
                var cambioInicial = claims.FirstOrDefault(claim => claim.Type == SeedData.RequirePasswordChangeClaim);
                if (cambioInicial is not null)
                {
                    var claimResult = await userManager.RemoveClaimAsync(usuario, cambioInicial);
                    if (!claimResult.Succeeded)
                    {
                        throw new InvalidOperationException("No se pudo completar el cambio inicial de contraseña.");
                    }
                }

                await signInManager.RefreshSignInAsync(usuario);
                return RedirectToAction("Index", "Home");
            }
            ValidarErrores(resultado);
            return View(changePassword);
        }

        private void ValidarErrores(IdentityResult resultado)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(String.Empty, error.Description);
            }
        }
    }
}
