using System.ComponentModel.DataAnnotations;

namespace HMS.Models
{
    public class DepartmentModels
    {
        public int? DepartmentID { get; set; }

        [Required(ErrorMessage = "Department name is required")]
        [StringLength(100, ErrorMessage = "Department name cannot exceed 100 characters")]
        public string DepartmentName { get; set; }

        [StringLength(300, ErrorMessage = "Description cannot exceed 300 characters")]
        public string Description { get; set; }

        [Required(ErrorMessage = "User is required")]
        public int UserID { get; set; }
    }
}
