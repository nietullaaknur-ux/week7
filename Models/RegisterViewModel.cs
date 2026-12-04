using System.ComponentModel.DataAnnotations;
namespace Week5.Models;
public class RegisterViewModel {
 [Required, EmailAddress] public string Email {get;set;} = "";
 [Required, StringLength(100)] public string FirstName {get;set;} = "";
 [Required, StringLength(100)] public string LastName {get;set;} = "";
 [Required, StringLength(100, MinimumLength=8), DataType(DataType.Password)] public string Password {get;set;} = "";
 [Required, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword {get;set;} = "";
}
public class LoginViewModel {
 [Required, EmailAddress] public string Email {get;set;} = "";
 [Required, DataType(DataType.Password)] public string Password {get;set;} = "";
}
