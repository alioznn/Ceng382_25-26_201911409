namespace MyRazorAuthApp.Models
{
    public class StudentGrade
    {
        public int Id { get; set; }
        public string StudentName { get; set; }
        public double Midterm { get; set; }
        public double Final { get; set; }
        public string LetterGrade { get; set; }
    }
}