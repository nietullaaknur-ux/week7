using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Week5.Data;
namespace Week5.Migrations;
[DbContext(typeof(AppDbContext))]
[Migration("202612030002_StudentProfile")]
public class StudentProfile : Migration {
 protected override void Up(MigrationBuilder m) {
 m.AddColumn<string>(name:"Specialty",table:"Students",type:"TEXT",nullable:false,defaultValue:"Информатика");
 m.AddColumn<string>(name:"ProfileImagePath",table:"Students",type:"TEXT",nullable:true);
 m.Sql("WITH sample(first,last,major) AS (VALUES ('Айару','Ахметова','Информатика'),('Аружан','Омарова','Информатика'),('Алихан','Алиев','Информатика'),('Мадина','Серикова','Информатика'),('Асан','Ким','Информатика'),('Дана','Абишева','Информатика'),('Ерлан','Нуров','Кибербезопасность'),('Амина','Исаева','Кибербезопасность'),('Нурлан','Каримов','Кибербезопасность'),('Сауле','Тлеуова','Кибербезопасность')), eligible(ok) AS MATERIALIZED (SELECT COUNT(*)=2 AND SUM(Id=1 AND FirstName='Алия' AND LastName='Иванова')=1 AND SUM(Id=2 AND FirstName='Данияр' AND LastName='Садыков')=1 FROM Students) INSERT INTO Students (FirstName,LastName,Specialty) SELECT first,last,major FROM sample,eligible WHERE ok");
 }
 protected override void Down(MigrationBuilder m) { m.Sql("ALTER TABLE Students DROP COLUMN ProfileImagePath"); m.Sql("ALTER TABLE Students DROP COLUMN Specialty"); }
}
