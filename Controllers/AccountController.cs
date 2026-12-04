using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Week5.Models;
namespace Week5.Controllers;
public class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, ILogger<AccountController> logger) : Controller {
 [AllowAnonymous, HttpGet] public IActionResult Register() => View();
 [AllowAnonymous, HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Register(RegisterViewModel model) {
  if(!ModelState.IsValid) { logger.LogWarning("Register validation failed"); return View(model); }
  if(await users.FindByEmailAsync(model.Email)!=null) { ModelState.AddModelError(nameof(model.Email),"Этот email уже зарегистрирован."); logger.LogWarning("Duplicate email"); return View(model); }
  var user = new ApplicationUser {UserName=model.Email,Email=model.Email,FirstName=model.FirstName,LastName=model.LastName};
  var result = await users.CreateAsync(user,model.Password);
  if(result.Succeeded) {
   var role = await users.AddToRoleAsync(user,"Student");
   if(role.Succeeded) return RedirectToAction(nameof(Login));
   var cleanup = await users.DeleteAsync(user); if(!cleanup.Succeeded) logger.LogError("Registration rollback failed"); result=role;
  }
  foreach(var error in result.Errors) { logger.LogWarning("Registration error: {Code}",error.Code); ModelState.AddModelError("",error.Code is "DuplicateEmail" or "DuplicateUserName" ? "Этот email уже зарегистрирован." : error.Description); }
  return View(model);
 }
 [AllowAnonymous, HttpGet] public IActionResult Login()=>View();
 [AllowAnonymous, HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Login(LoginViewModel model) {
  if(!ModelState.IsValid) return View(model);
  var result=await signIn.PasswordSignInAsync(model.Email,model.Password,false,true);
  if(result.Succeeded) return RedirectToAction("Index","Students");
  ModelState.AddModelError("","Неверный email или пароль, либо вход временно заблокирован."); return View(model);
 }
 [Authorize, HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction(nameof(Login)); }
 [AllowAnonymous] public IActionResult AccessDenied() { Response.StatusCode=403; return View(); }
}
