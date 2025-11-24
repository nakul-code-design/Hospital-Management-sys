using ClosedXML.Excel;
using HMS.Helplers;
using HMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace HMS.Controllers
{
    public class DoctorDepartmentController : Controller
    {
        private IConfiguration _configuration;
        public DoctorDepartmentController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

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
                TempData["ErrorMessage"] = "Error fetching users: " + ex.Message;
            }
            return userList;
        }

        private List<DoctorModels> GetDoctortUsingSelectAllDoctor()
        {
            var DoctorList = new List<DoctorModels>();
            try
            {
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
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error fetching doctors: " + ex.Message;
            }
            return DoctorList;
        }

        private List<DepartmentModels> GetDepartmentUsingSelectAllDepartment()
        {
            var DepartmentList = new List<DepartmentModels>();
            try
            {
                string connectionString = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(connectionString);
                connection.Open();

                using SqlCommand command = new SqlCommand("PR_Department_SelectAll", connection);
                command.CommandType = CommandType.StoredProcedure;
                SqlDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    DepartmentList.Add(new DepartmentModels
                    {
                        DepartmentID = Convert.ToInt32(reader["DepartmentID"]),
                        DepartmentName = reader["DepartmentName"].ToString(),
                    });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error fetching departments: " + ex.Message;
            }
            return DepartmentList;
        }

        public IActionResult DoctorDepartmentDelete(string  enc_DoctorDepartmentID)
        {
            try
            {
                string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(ConnectionStrings);
                connection.Open();
                int DoctorDepartmentID = Convert.ToInt32(URL_Encryption.Decrypt(enc_DoctorDepartmentID));
                using SqlCommand command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PR_DoctorDepartment_DeleteByID";
                command.Parameters.Add("@DoctorDepartmentID", SqlDbType.Int).Value = DoctorDepartmentID;
                command.ExecuteNonQuery();

                TempData["SuccessMessage"] = "Doctor Department deleted successfully!";
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547) // FK constraint violation
                {
                    TempData["ErrorMessage"] = "Cannot delete this user because it is linked with other records.";
                }
                else
                {
                    TempData["ErrorMessage"] = "SQL Error while deleting: " + ex.Message;
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Unexpected error while deleting: " + ex.Message;
            }

            return RedirectToAction("DoctorDepartmentList");
        }

        public IActionResult DoctorDepartmentList()
        {
            try
            {
                string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(ConnectionStrings);
                connection.Open();

                using SqlCommand command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PR_DoctorDepartment_SelectAll";
                SqlDataReader SellectAll = command.ExecuteReader();

                DataTable table = new DataTable();
                table.Load(SellectAll);
                return View(table);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error loading doctor department list: " + ex.Message;
                return View(new DataTable());
            }
        }

        public IActionResult DoctorDepartmentAddEdit(string  enc_DoctorDepartmentID)
        {
            DoctorDepartmentModels doctordepartment = new DoctorDepartmentModels();
            try
            {
                if (!string.IsNullOrEmpty(enc_DoctorDepartmentID))
                {
                    string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                    using SqlConnection connection = new SqlConnection(ConnectionStrings);
                    connection.Open();
                    int DoctorDepartmentID = Convert.ToInt32(URL_Encryption.Decrypt(enc_DoctorDepartmentID));
                    using SqlCommand command = connection.CreateCommand();
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "PR_DoctorDepartment_SelectByID";
                    command.Parameters.AddWithValue("@DoctorDepartmentID", DoctorDepartmentID);
                    SqlDataReader render = command.ExecuteReader();
                    DataTable table = new DataTable();
                    table.Load(render);
                    foreach (DataRow row in table.Rows)
                    {
                        doctordepartment.DoctorID = (int)row["DoctorID"];
                        doctordepartment.DepartmentID = (int)row["DepartmentID"];
                        doctordepartment.UserID = (int)row["UserID"];
                    }
                    ViewBag.UserList = GetUsertUsingSelectAllUser();
                    ViewBag.DoctorList = GetDoctortUsingSelectAllDoctor();
                    ViewBag.DepartmentList = GetDepartmentUsingSelectAllDepartment();
                    return View("DoctorDepartmentAddEdit", doctordepartment);
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error loading form: " + ex.Message;
            }

            ViewBag.UserList = GetUsertUsingSelectAllUser();
            ViewBag.DoctorList = GetDoctortUsingSelectAllDoctor();
            ViewBag.DepartmentList = GetDepartmentUsingSelectAllDepartment();
            return View();
        }

        [HttpPost]
        public IActionResult DoctorDepartmentAddEdit(DoctorDepartmentModels doctordepartmentModels)
        {

            ViewBag.UserList = GetUsertUsingSelectAllUser();
            ViewBag.DoctorList = GetDoctortUsingSelectAllDoctor();
            ViewBag.DepartmentList = GetDepartmentUsingSelectAllDepartment();
            if (!ModelState.IsValid)
            {
                return View(doctordepartmentModels);
            }
            try
            {
                string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(ConnectionStrings);
                connection.Open();

                using SqlCommand command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;

                if (doctordepartmentModels.DoctorDepartmentID > 0)
                {
                    command.CommandText = "PR_DoctorDepartment_UpdateById";
                    command.Parameters.Add("@DoctorDepartmentID", SqlDbType.Int).Value = doctordepartmentModels.DoctorDepartmentID;
                }
                else
                {
                    command.CommandText = "PR_DoctorDepartment_Insert";
                }

                command.Parameters.Add("@UserID", SqlDbType.Int).Value = doctordepartmentModels.UserID;
                command.Parameters.Add("@DoctorID", SqlDbType.Int).Value = doctordepartmentModels.DoctorID;
                command.Parameters.Add("@DepartmentID", SqlDbType.Int).Value = doctordepartmentModels.DepartmentID;
                command.ExecuteNonQuery();

                TempData["SuccessMessage"] = "Doctor Department saved successfully!";
                return RedirectToAction("DoctorDepartmentList");
            }

            catch (SqlException ex)
            {
                ViewBag.ErrorMessage = "Database error: " + ex.Message;
                return View(doctordepartmentModels);
            }

            
        }

        [HttpGet]
        public IActionResult ExportToExcel()
        {
            try
            {
                DataTable dt = RetrieveData("PR_DoctorDepartment_SelectAll");

                using (var workbook = new XLWorkbook())
                {
                    workbook.Worksheets.Add(dt, "DoctorDepartment");

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();

                        return File(
                            content,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            "DoctorDepartment.xlsx"
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error exporting to Excel: " + ex.Message;
                return RedirectToAction("DoctorDepartmentList");
            }
        }

        public DataTable RetrieveData(String SP, int? PKID = 0, String PKName = "")
        {
            DataTable dt = new DataTable();
            try
            {
                using SqlConnection conn = new SqlConnection(this._configuration.GetConnectionString("DB_Strings"));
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
