using ClosedXML.Excel;
using HMS.Helplers;
using HMS.Models;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;

namespace HMS.Controllers
{
    public class PatientController : Controller
    {
        private readonly IConfiguration _configuration;
        public PatientController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ✅ Get all users (for dropdown)
        private List<UserModels> GetUsertUsingSelectAllUser()
        {
            var userList = new List<UserModels>();
            try
            {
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
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error loading users: " + ex.Message;
            }
            return userList;
        }

        // ✅ Delete Patient
        public IActionResult PatientDelete(string enc_PatientID)
        {
            try
            {
                string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(ConnectionStrings);
                connection.Open();

                using SqlCommand command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PR_Patient_DeleteByID";
                int PatientID = Convert.ToInt32(URL_Encryption.Decrypt(enc_PatientID));
                command.Parameters.Add("@PatientID", SqlDbType.Int).Value = PatientID;
                command.ExecuteNonQuery();

                TempData["SuccessMessage"] = "Patient deleted successfully.";
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547) // foreign key constraint
                    TempData["ErrorMessage"] = "Cannot delete this patient because it is linked with other records.";
                else
                    TempData["ErrorMessage"] = "Database error while deleting: " + ex.Message;
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Unexpected error: " + ex.Message;
            }
            return RedirectToAction("PatientList");
        }

        // ✅ Patient List
        public IActionResult PatientList()
        {
            DataTable table = new DataTable();
            try
            {
                string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(ConnectionStrings);
                connection.Open();

                using SqlCommand command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PR_Patient_SelectAll";
                SqlDataReader SellectAll = command.ExecuteReader();
                table.Load(SellectAll);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error loading patients: " + ex.Message;
            }
            return View(table);
        }

        // ✅ GET: Add/Edit
        public IActionResult PatientAddEdit(string enc_PatientID)
        {
            PatientModels patient = new PatientModels();
            try
            {
                if (!string.IsNullOrEmpty(enc_PatientID))
                {
                    string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                    using SqlConnection connection = new SqlConnection(ConnectionStrings);
                    connection.Open();

                    using SqlCommand command = connection.CreateCommand();
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "PR_Patient_SelectByID";
                    int PatientID = Convert.ToInt32(URL_Encryption.Decrypt(enc_PatientID));
                    command.Parameters.AddWithValue("@PatientID", PatientID);
                    SqlDataReader render = command.ExecuteReader();
                    DataTable table = new DataTable();
                    table.Load(render);

                    foreach (DataRow row in table.Rows)
                    {
                        patient.PatientID = PatientID;   // ✅ FIXED
                        patient.UserID = (int)row["UserID"];
                        patient.Name = (string)row["UserName"];
                        patient.DateOfBirth = (DateTime)row["DateOfBirth"];
                        patient.Email = (string)row["Email"];
                        patient.Gender = (string)row["Gender"];
                        patient.Phone = (string)row["Phone"];
                        patient.State = (string)row["State"];
                        patient.City = (string)row["City"];
                        patient.Address = (string)row["Address"];
                    }

                    ViewBag.UserList = GetUsertUsingSelectAllUser();
                    return View("PatientAddEdit", patient);
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error loading patient details: " + ex.Message;
            }

            ViewBag.UserList = GetUsertUsingSelectAllUser();
            return View();
        }

        // ✅ POST: Add/Edit
        [HttpPost]
        public IActionResult PatientAddEdit(PatientModels patientModels)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                    using SqlConnection connection = new SqlConnection(ConnectionStrings);
                    connection.Open();

                    using SqlCommand command = connection.CreateCommand();
                    command.CommandType = CommandType.StoredProcedure;

                    if (patientModels.PatientID > 0) // ✅ Update
                    {
                        command.CommandText = "PR_Patient_UpdateById";
                        command.Parameters.AddWithValue("@PatientID", patientModels.PatientID);
                    }
                    else // ✅ Insert
                    {
                        command.CommandText = "PR_Patient_Insert";
                    }

                    command.Parameters.Add("@Name", SqlDbType.VarChar).Value = patientModels.Name;
                    command.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = patientModels.DateOfBirth;
                    command.Parameters.Add("@Gender", SqlDbType.VarChar).Value = patientModels.Gender;
                    command.Parameters.Add("@Email", SqlDbType.VarChar).Value = patientModels.Email;
                    command.Parameters.Add("@Phone", SqlDbType.VarChar).Value = patientModels.Phone;
                    command.Parameters.Add("@Address", SqlDbType.VarChar).Value = patientModels.Address;
                    command.Parameters.Add("@City", SqlDbType.VarChar).Value = patientModels.City;
                    command.Parameters.Add("@State", SqlDbType.VarChar).Value = patientModels.State;
                    command.Parameters.Add("@UserID", SqlDbType.Int).Value = patientModels.UserID;

                    command.ExecuteNonQuery();

                    TempData["SuccessMessage"] = patientModels.PatientID > 0
                        ? "Patient updated successfully."
                        : "Patient added successfully.";
                }
                catch (SqlException ex)
                {
                    TempData["ErrorMessage"] = "Database error: " + ex.Message;
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = "Unexpected error: " + ex.Message;
                }

                return RedirectToAction("PatientList");
            }
            return View(patientModels);
        }

        // ✅ Export Patients
        [HttpGet]
        public IActionResult ExportToExcel()
        {
            try
            {
                DataTable dt = RetrieveData("PR_Patient_SelectAll");
                using var workbook = new XLWorkbook();
                workbook.Worksheets.Add(dt, "Patient");

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                var content = stream.ToArray();

                return File(
                    content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "Patient.xlsx"
                );
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error exporting to Excel: " + ex.Message;
                return RedirectToAction("PatientList");
            }
        }

        // ✅ Helper
        public DataTable RetrieveData(string SP, int? PKID = 0, string PKName = "")
        {
            DataTable dt = new DataTable();
            try
            {
                using SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("DB_Strings"));
                conn.Open();

                using SqlCommand cmd = conn.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = SP;

                if (PKID != 0)
                {
                    cmd.Parameters.AddWithValue("@" + PKName, PKID);
                }

                SqlDataReader reader = cmd.ExecuteReader();
                dt.Load(reader);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error retrieving data: " + ex.Message;
            }
            return dt;
        }
    }
}
