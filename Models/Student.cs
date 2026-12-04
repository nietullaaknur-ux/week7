using System.ComponentModel.DataAnnotations;
namespace Week5.Models;
public class Student {
 public int Id {get;set;}
 [Required, StringLength(100)] public string FirstName {get;set;} = "";
 [Required, StringLength(100)] public string LastName {get;set;} = "";
 [Required, StringLength(150)] public string Specialty {get;set;} = "";
 public string? ProfileImagePath {get;set;}
}
public record StudentListViewModel(IReadOnlyList<Student> Students, string SearchString, int PageNumber, int TotalPages);
