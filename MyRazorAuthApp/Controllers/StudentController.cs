using Microsoft.AspNetCore.Mvc;
using MyRazorAuthApp.Models;
using System.Collections.Generic;

namespace MyRazorAuthApp.Controllers
{
    public class StudentController : Controller
    {
        public IActionResult Index()
        {
            var students = new List<StudentGrade>
            {
                new StudentGrade { Id = 1, StudentName = "Ayşe", Midterm = 70, Final = 80, LetterGrade = CalculateLetter(70, 80) },
                new StudentGrade { Id = 2, StudentName = "Mehmet", Midterm = 55, Final = 60, LetterGrade = CalculateLetter(55, 60) },
                new StudentGrade { Id = 3, StudentName = "Zeynep", Midterm = 90, Final = 75, LetterGrade = CalculateLetter(90, 75) }
            };

            return View(students);
        }

        [HttpGet]
        public IActionResult Edit()
        {
            var students = new List<StudentGrade>
            {
                new StudentGrade { Id = 1, StudentName = "Ayşe" },
                new StudentGrade { Id = 2, StudentName = "Mehmet" },
                new StudentGrade { Id = 3, StudentName = "Zeynep" }
            };

            return View(students);
        }

        [HttpPost]
        public IActionResult Edit(List<StudentGrade> students)
        {
            foreach (var student in students)
            {
                student.LetterGrade = CalculateLetter(student.Midterm, student.Final);
            }

            return View("Index", students);
        }

        private string CalculateLetter(double midterm, double final)
        {
            double average = midterm * 0.4 + final * 0.6;

            if (average >= 90) return "AA";
            else if (average >= 85) return "BA";
            else if (average >= 80) return "BB";
            else if (average >= 75) return "CB";
            else if (average >= 70) return "CC";
            else if (average >= 60) return "DC";
            else if (average >= 50) return "DD";
            else if (average >= 40) return "FD";
            else return "FF";
        }
    }
}