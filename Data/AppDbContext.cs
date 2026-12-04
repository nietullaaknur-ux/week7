using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Week5.Models;
namespace Week5.Data;
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options) {
 protected override void OnModelCreating(ModelBuilder builder) {
  base.OnModelCreating(builder);
  builder.Entity<Student>().HasData(Enumerable.Range(1,12).Select(i => new Student { Id=i, FirstName=new[]{"Алия","Данияр","Айару","Аружан","Алихан","Мадина","Асан","Дана","Ерлан","Амина","Нурлан","Сауле"}[i-1], LastName=new[]{"Иванова","Садыков","Ахметова","Омарова","Алиев","Серикова","Ким","Абишева","Нуров","Исаева","Каримов","Тлеуова"}[i-1], Specialty=i<=8 ? "Информатика" : "Кибербезопасность" }).ToArray());
 }
 public DbSet<Student> Students => Set<Student>();
}
