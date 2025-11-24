using System.ComponentModel.DataAnnotations;

namespace HMS.Models
{
    public class DoctorDepartmentModels
    {
        public int? DoctorDepartmentID { get; set; }

        [Required(ErrorMessage = "Doctor is required")]
        public int DoctorID { get; set; }

        [Required(ErrorMessage = "Department is required")]
        public int DepartmentID { get; set; }

        [Required(ErrorMessage = "User is required")]
        public int UserID { get; set; }
    }
}
