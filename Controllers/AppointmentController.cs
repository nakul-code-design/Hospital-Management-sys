using ClosedXML.Excel;
using HMS.Helplers;
using HMS.Models;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;

namespace HMS.Controllers
{
    public class AppointmentController : Controller
    {
        private IConfiguration _configuration;
        public AppointmentController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private List<UserModels> GetUsertUsingSelectAllUser()
        {
            var userList = new List<UserModels>();
            string connectionString = _configuration.GetConnectionString("DB_Strings");

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();
            using SqlCommand command = new SqlCommand("PR_User_SelectAll", connection);
            command.CommandType = CommandType.StoredProcedure;

            SqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                userList.Add(new UserModels
                {
                    UserID = Convert.ToInt32(reader["UserID"]),
                    UserName = reader["UserName"].ToString(),
                });
            }
            return userList;
        }

        private List<DoctorModels> GetDoctortUsingSelectAllDoctor()
        {
            var DoctorList = new List<DoctorModels>();
            string connectionString = _configuration.GetConnectionString("DB_Strings");

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();
            using SqlCommand command = new SqlCommand("PR_Doctor_SelectAll", connection);
            command.CommandType = CommandType.StoredProcedure;

            SqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                DoctorList.Add(new DoctorModels
                {
                    DoctorID = Convert.ToInt32(reader["DoctorID"]),
                    Name = reader["Name"].ToString(),
                });
            }
            return DoctorList;
        }

        private List<PatientModels> GetPatienttUsingSelectAllPatient()
        {
            var PatientList = new List<PatientModels>();
            string connectionString = _configuration.GetConnectionString("DB_Strings");

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();
            using SqlCommand command = new SqlCommand("PR_Patient_SelectAll", connection);
            command.CommandType = CommandType.StoredProcedure;

            SqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                PatientList.Add(new PatientModels
                {
                    PatientID = Convert.ToInt32(reader["PatientID"]),
                    Name = reader["Name"].ToString(),
                });
            }
            return PatientList;
        }

        public IActionResult AppointmentDelete(string  enc_AppointmentID)
        {
            try
            {
                int AppointmentID = Convert.ToInt32(URL_Encryption.Decrypt(enc_AppointmentID));
                using SqlConnection connection = new SqlConnection(_configuration.GetConnectionString("DB_Strings"));
                connection.Open();
                SqlCommand command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PR_Appointment_DeleteByID";
                command.Parameters.Add("@AppointmentID", SqlDbType.Int).Value = AppointmentID;
                command.ExecuteNonQuery();
                return RedirectToAction("AppointmentList");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547) // FK violation
                {
                    return RedirectToAction("AppointmentList", new { errorMessage = "Cannot delete this appointment because it is linked with other records." });
                }
                return RedirectToAction("AppointmentList", new { errorMessage = "Database error: " + ex.Message });
            }
            catch (Exception ex)
            {
                return RedirectToAction("AppointmentList", new { errorMessage = "Unexpected error: " + ex.Message });
            }
        }

        public IActionResult AppointmentList(string? errorMessage = null)
        {
            try
            {
                using SqlConnection connection = new SqlConnection(_configuration.GetConnectionString("DB_Strings"));
                connection.Open();
                SqlCommand command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PR_Appointment_SelectAll";
                SqlDataReader SellectAll = command.ExecuteReader();

                DataTable table = new DataTable();
                table.Load(SellectAll);

                ViewBag.ErrorMessage = errorMessage;
                return View(table);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Error loading appointments: " + ex.Message;
                return View(new DataTable());
            }
        }

        [HttpGet]  // ✅ Explicitly mark this as GET
        public IActionResult AppointmentAddEdit(string  enc_AppointmentID)
        {
            AppointmentModels appointment = new AppointmentModels();

            try
            {
                if (!string.IsNullOrEmpty(enc_AppointmentID))
                {
                    int AppointmentID = Convert.ToInt32(URL_Encryption.Decrypt(enc_AppointmentID));
                    using SqlConnection connection = new SqlConnection(_configuration.GetConnectionString("DB_Strings"));
                    connection.Open();
                    SqlCommand command = connection.CreateCommand();
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "PR_Appointment_SelectByID";
                    command.Parameters.AddWithValue("@AppointmentID", AppointmentID);

                    SqlDataReader render = command.ExecuteReader();
                    DataTable table = new DataTable();
                    table.Load(render);

                    foreach (DataRow row in table.Rows)
                    {
                        appointment.AppointmentID = (int)row["AppointmentID"];
                        appointment.DoctorID = (int)row["DoctorID"];
                        appointment.PatientID = (int)row["PatientID"];
                        appointment.AppointmentDate = (DateTime)row["AppointmentDate"];
                        appointment.AppointmentStatus = (string)row["AppointmentStatus"];
                        appointment.Description = (string)row["Description"];
                        appointment.SpecialRemarks = (string)row["SpecialRemarks"];
                        appointment.TotalConsultedAmount = (decimal)row["TotalConsultedAmount"];
                        appointment.UserID = (int)row["UserID"];
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Error loading appointment: " + ex.Message;
            }

            ViewBag.UserList = GetUsertUsingSelectAllUser();
            ViewBag.DoctorList = GetDoctortUsingSelectAllDoctor();
            ViewBag.PatientList = GetPatienttUsingSelectAllPatient();
            return View("AppointmentAddEdit", appointment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]  // ✅ better security
        public IActionResult AppointmentAddEdit(AppointmentModels appointmentModels)
        {
            if (!ModelState.IsValid)
            {
                // ✅ Debug: collect validation errors
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                ViewBag.ErrorMessage = "Validation failed: " + string.Join("; ", errors);

                ViewBag.UserList = GetUsertUsingSelectAllUser();
                ViewBag.DoctorList = GetDoctortUsingSelectAllDoctor();
                ViewBag.PatientList = GetPatienttUsingSelectAllPatient();
                return View(appointmentModels);
            }

            try
            {
                using SqlConnection connection = new SqlConnection(_configuration.GetConnectionString("DB_Strings"));
                connection.Open();
                SqlCommand command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;

                if (appointmentModels.AppointmentID > 0)
                {
                    command.CommandText = "PR_Appointment_UpdateByID";
                    command.Parameters.Add("@AppointmentID", SqlDbType.Int).Value = appointmentModels.AppointmentID;
                }
                else
                {
                    command.CommandText = "PR_Appointment_Insert";
                }

                command.Parameters.Add("@DoctorID", SqlDbType.Int).Value = appointmentModels.DoctorID;
                command.Parameters.Add("@PatientID", SqlDbType.Int).Value = appointmentModels.PatientID;
                command.Parameters.Add("@AppointmentDate", SqlDbType.DateTime).Value = appointmentModels.AppointmentDate;
                command.Parameters.Add("@AppointmentStatus", SqlDbType.VarChar).Value = appointmentModels.AppointmentStatus;
                command.Parameters.Add("@Description", SqlDbType.VarChar).Value = appointmentModels.Description ?? (object)DBNull.Value;
                command.Parameters.Add("@SpecialRemarks", SqlDbType.VarChar).Value = appointmentModels.SpecialRemarks ?? (object)DBNull.Value;
                command.Parameters.Add("@UserID", SqlDbType.Int).Value = appointmentModels.UserID;

                // ✅ Fixed decimal precision
                var amountParam = command.Parameters.Add("@TotalConsultedAmount", SqlDbType.Decimal);
                amountParam.Precision = 18;
                amountParam.Scale = 2;
                amountParam.Value = appointmentModels.TotalConsultedAmount;

                command.ExecuteNonQuery();
                return RedirectToAction("AppointmentList");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627) // duplicate key
                {
                    ViewBag.ErrorMessage = "Duplicate entry. Please use another unique value.";
                }
                else
                {
                    ViewBag.ErrorMessage = "Database error: " + ex.Message;
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Unexpected error: " + ex.Message;
            }

            // ✅ repopulate dropdowns when error
            ViewBag.UserList = GetUsertUsingSelectAllUser();
            ViewBag.DoctorList = GetDoctortUsingSelectAllDoctor();
            ViewBag.PatientList = GetPatienttUsingSelectAllPatient();
            return View(appointmentModels);
        }

        [HttpGet]
        public IActionResult ExportToExcel()
        {
            try
            {
                DataTable dt = RetrieveData("PR_Appointment_SelectAll");

                using var workbook = new XLWorkbook();
                workbook.Worksheets.Add(dt, "Appointment");

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                var content = stream.ToArray();

                return File(
                    content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "Appointment.xlsx"
                );
            }
            catch (Exception ex)
            {
                return RedirectToAction("AppointmentList", new { errorMessage = "Export failed: " + ex.Message });
            }
        }

        public DataTable RetrieveData(String SP, int? PKID = 0, String PKName = "")
        {
            using SqlConnection conn = new SqlConnection(this._configuration.GetConnectionString("DB_Strings"));
            conn.Open();

            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = SP;
            if (PKID != 0)
            {
                cmd.Parameters.AddWithValue("@" + PKName, PKID);
            }
            SqlDataReader reader = cmd.ExecuteReader();
            DataTable dt = new DataTable();
            dt.Load(reader);

            return dt;
        }
    }
}
