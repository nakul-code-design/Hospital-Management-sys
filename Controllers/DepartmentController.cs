using ClosedXML.Excel;
using HMS.Models;
using HMS.Helplers;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;

namespace HMS.Controllers
{
    public class DepartmentController : Controller
    {
        private readonly IConfiguration _configuration;

        public DepartmentController(IConfiguration configuration)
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
                using SqlDataReader reader = command.ExecuteReader();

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
                // fallback: empty list
                ViewBag.ErrorMessage = "Error loading user list: " + ex.Message;
            }
            return userList;
        }

        public IActionResult DepartmentDelete(string enc_DepartmentID)
        {
            try
            {
                int DepartmentID = Convert.ToInt32(URL_Encryption.Decrypt(enc_DepartmentID));
                string connectionString = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(connectionString);
                connection.Open();
                using SqlCommand command = new SqlCommand("PR_Department_DeleteByID", connection);
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@DepartmentID", SqlDbType.Int).Value = DepartmentID;
                command.ExecuteNonQuery();

                return RedirectToAction("DepartmentList");
            }
            catch (SqlException ex) when (ex.Number == 547) // foreign key violation
            {
                return RedirectToAction("DepartmentList", new { errorMessage = "Cannot delete this department because it is linked with other records." });
            }
            catch (SqlException ex)
            {
                return RedirectToAction("DepartmentList", new { errorMessage = "Database error: " + ex.Message });
            }
            catch (Exception ex)
            {
                return RedirectToAction("DepartmentList", new { errorMessage = "Unexpected error: " + ex.Message });
            }
        }

        public IActionResult DepartmentList(string errorMessage = "")
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(connectionString);
                connection.Open();

                using SqlCommand command = new SqlCommand("PR_Department_SelectAll", connection);
                command.CommandType = CommandType.StoredProcedure;

                using SqlDataReader reader = command.ExecuteReader();
                DataTable table = new DataTable();
                table.Load(reader);

                ViewBag.ErrorMessage = errorMessage;
                return View(table);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Error loading departments: " + ex.Message;
                return View(new DataTable());
            }
        }

        public IActionResult DepartmentAddEdit(string enc_DepartmentID)
        {
            DepartmentModels department = new DepartmentModels();
            try
            {
                if (!string.IsNullOrEmpty(enc_DepartmentID))
                {
                    int DepartmentID = Convert.ToInt32(URL_Encryption.Decrypt(enc_DepartmentID));
                    string connectionString = _configuration.GetConnectionString("DB_Strings");
                    using SqlConnection connection = new SqlConnection(connectionString);
                    connection.Open();

                    using SqlCommand command = new SqlCommand("PR_Department_SelectByID", connection);
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@DepartmentID", DepartmentID);

                    using SqlDataReader reader = command.ExecuteReader();
                    DataTable table = new DataTable();
                    table.Load(reader);

                    foreach (DataRow row in table.Rows)
                    {
                        department.DepartmentID = Convert.ToInt32(row["DepartmentID"]);
                        department.DepartmentName = Convert.ToString(row["DepartmentName"]);
                        department.Description = Convert.ToString(row["Description"]);
                        department.UserID = Convert.ToInt32(row["UserID"]);
                    }
                }

                // Always populate UserList for both add and edit
                ViewBag.UserList = GetUsertUsingSelectAllUser();
                return View("DepartmentAddEdit", department);
            }
            catch (Exception ex)
            {
                return RedirectToAction("DepartmentList", new { errorMessage = "Error loading department: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult DepartmentAddEdit(DepartmentModels departmentModels)
        {
            // Always repopulate UserList (for POST-back on validation error)
            ViewBag.UserList = GetUsertUsingSelectAllUser();

            if (!ModelState.IsValid)
            {
                return View(departmentModels);
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(connectionString);
                connection.Open();

                using SqlCommand command = new SqlCommand
                {
                    Connection = connection,
                    CommandType = CommandType.StoredProcedure
                };

                if (departmentModels.DepartmentID > 0)
                {
                    command.CommandText = "PR_Department_UpdateByID";
                    command.Parameters.Add("@DepartmentID", SqlDbType.Int).Value = departmentModels.DepartmentID;
                }
                else
                {
                    command.CommandText = "PR_Department_Insert";
                }

                command.Parameters.Add("@DepartmentName", SqlDbType.VarChar).Value = departmentModels.DepartmentName;
                command.Parameters.Add("@Description", SqlDbType.VarChar).Value = departmentModels.Description;
                command.Parameters.Add("@UserID", SqlDbType.Int).Value = departmentModels.UserID;

                command.ExecuteNonQuery();
                return RedirectToAction("DepartmentList");
            }
            catch (SqlException ex)
            {
                ViewBag.ErrorMessage = "Database error: " + ex.Message;
                return View(departmentModels);
            }
        }

        [HttpGet]
        public IActionResult ExportToExcel()
        {
            try
            {
                DataTable dt = RetrieveData("PR_Department_SelectAll");

                using (var workbook = new XLWorkbook())
                {
                    workbook.Worksheets.Add(dt, "Department");

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();

                        return File(
                            content,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            "Department.xlsx"
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                return RedirectToAction("DepartmentList", new { errorMessage = "Error exporting data: " + ex.Message });
            }
        }

        public DataTable RetrieveData(String SP, int? PKID = 0, String PKName = "")
        {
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

                using SqlDataReader reader = cmd.ExecuteReader();
                DataTable dt = new DataTable();
                dt.Load(reader);

                return dt;
            }
            catch (Exception ex)
            {
                // return empty if failed
                DataTable dt = new DataTable();
                dt.Columns.Add("Error");
                dt.Rows.Add("Error retrieving data: " + ex.Message);
                return dt;
            }
        }
    }
}
