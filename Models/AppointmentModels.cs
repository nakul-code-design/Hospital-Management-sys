using System;
using System.ComponentModel.DataAnnotations;

namespace HMS.Models
{
    public class AppointmentModels
    {
        public int? AppointmentID { get; set; }

        [Required(ErrorMessage = "Doctor is required")]
        public int DoctorID { get; set; }

        [Required(ErrorMessage = "Patient is required")]
        public int PatientID { get; set; }

        [Required(ErrorMessage = "Appointment date is required")]
        [DataType(DataType.DateTime)]
        public DateTime AppointmentDate { get; set; }

        [Required(ErrorMessage = "Status is required")]
        public string AppointmentStatus { get; set; }

        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string Description { get; set; }

        [StringLength(300, ErrorMessage = "Special remarks cannot exceed 300 characters")]
        public string SpecialRemarks { get; set; }

        [Required(ErrorMessage = "User is required")]
        public int UserID { get; set; }

        [Required(ErrorMessage = "Consulted amount is required")]
        [Range(1, 20000, ErrorMessage = "Enter valid amount between 0 to 20000")]
        public decimal TotalConsultedAmount { get; set; }
    }
}
