using ClosedXML.Excel;
using HMS.Helplers;

using HMS.Models;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;
using static HMS.Helplers.URL_Encryption;

namespace HMS.Controllers
{
    public class UserController : Controller
    {
        private IConfiguration _configuration;
        public UserController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [CheckAccess]   // ✅ Protected
        public IActionResult UserList(string errorMessage = "")
        {
            try
            {
                string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                using (SqlConnection connection = new SqlConnection(ConnectionStrings))
                {
                    connection.Open();
                    SqlCommand command = connection.CreateCommand();
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "PR_User_SelectAll";
                    SqlDataReader SellectAll = command.ExecuteReader();
                    DataTable table = new DataTable();
                    table.Load(SellectAll);

                    ViewBag.ErrorMessage = errorMessage;
                    return View(table);
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Something went wrong while fetching users: " + ex.Message;
                return View(new DataTable());
            }
        }

        [CheckAccess]
        public IActionResult UserDelete(string enc_UserID)
        {
            try
            {
                string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                using (SqlConnection connection = new SqlConnection(ConnectionStrings))
                {
                    connection.Open();
                    SqlCommand command = connection.CreateCommand();
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "PR_User_DeleteByID";
                    int UserID = Convert.ToInt32(URL_Encryption.Decrypt(enc_UserID));
                    command.Parameters.Add("@UserID", SqlDbType.Int).Value = UserID;
                    command.ExecuteNonQuery();
                }
                return RedirectToAction("UserList");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                {
                    return RedirectToAction("UserList", new { errorMessage = "Cannot delete this user because it is linked with other records." });
                }
                return RedirectToAction("UserList", new { errorMessage = "Database error: " + ex.Message });
            }
            catch (Exception ex)
            {
                return RedirectToAction("UserList", new { errorMessage = "Unexpected error: " + ex.Message });
            }
        }

        [CheckAccess]
        public IActionResult UserAddEdit(string enc_UserID)
        {
            try
            {
                UserModels user = new UserModels();
                if (!string.IsNullOrEmpty(enc_UserID))
                {
                    string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                    using (SqlConnection connection = new SqlConnection(ConnectionStrings))
                    {
                        connection.Open();

                        SqlCommand command = connection.CreateCommand();
                        command.CommandType = CommandType.StoredProcedure;
                        command.CommandText = "PR_User_SelectByID";
                        int UserID = Convert.ToInt32(URL_Encryption.Decrypt(enc_UserID));
                        command.Parameters.AddWithValue("@UserID", UserID);
                        SqlDataReader render = command.ExecuteReader();
                        DataTable table = new DataTable();
                        table.Load(render);
                        foreach (DataRow row in table.Rows)
                        {
                            user.UserID = (int)row["UserID"];
                            user.UserName = (string)row["UserName"];
                            user.Email = (string)row["Email"];
                            user.Password = (string)row["Password"];
                            user.MobileNo = (string)row["MobileNo"];
                        }
                        return View("UserAddEdit", user);
                    }
                }
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Error loading user details: " + ex.Message;
                return RedirectToAction("UserList", new { errorMessage = "Error loading user details." });
            }
        }

        [HttpPost]
        [CheckAccess]
        public IActionResult UserAddEdit(UserModels userModels)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    string ConnectionStrings = _configuration.GetConnectionString("DB_Strings");
                    using (SqlConnection connection = new SqlConnection(ConnectionStrings))
                    {
                        connection.Open();
                        SqlCommand command = connection.CreateCommand();
                        command.CommandType = CommandType.StoredProcedure;
                        if (userModels.UserID > 0)
                        {
                            command.CommandText = "PR_User_UpdateById";
                            command.Parameters.AddWithValue("@UserID", userModels.UserID);
                        }
                        else
                        {
                            command.CommandText = "PR_User_Insert";
                        }
                        command.Parameters.Add("@UserName", SqlDbType.VarChar).Value = userModels.UserName;
                        command.Parameters.Add("@Email", SqlDbType.VarChar).Value = userModels.Email;
                        command.Parameters.Add("@Password", SqlDbType.VarChar).Value = userModels.Password;
                        command.Parameters.Add("@MobileNo", SqlDbType.VarChar).Value = userModels.MobileNo;
                        command.ExecuteNonQuery();
                    }
                    return RedirectToAction("UserList");
                }
                catch (Exception ex)
                {
                    ViewBag.ErrorMessage = "Error saving user: " + ex.Message;
                }
            }
            return View(userModels);
        }

        [HttpGet]
        [CheckAccess]   // ✅ Protect Excel export
        public IActionResult ExportToExcel()
        {
            try
            {
                DataTable dt = RetrieveData("PR_User_SelectAll");

                using (var workbook = new XLWorkbook())
                {
                    workbook.Worksheets.Add(dt, "User");

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();

                        return File(
                            content,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            "User.xlsx"
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                return RedirectToAction("UserList", new { errorMessage = "Error exporting data: " + ex.Message });
            }
        }

        public DataTable RetrieveData(String SP, int? PKID = 0, String PKName = "")
        {
            using (SqlConnection conn = new SqlConnection(this._configuration.GetConnectionString("DB_Strings")))
            {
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

        // 🚫 Do NOT put [CheckAccess] here – user must reach login without session
        public IActionResult UserLogin(UserLoginModel userLoginModel)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    string connectionString = this._configuration.GetConnectionString("DB_Strings");
                    SqlConnection sqlConnection = new SqlConnection(connectionString);
                    sqlConnection.Open();
                    SqlCommand sqlCommand = sqlConnection.CreateCommand();
                    sqlCommand.CommandType = System.Data.CommandType.StoredProcedure;
                    sqlCommand.CommandText = "PR_User_ValidateLogin";
                    sqlCommand.Parameters.Add("@Username", SqlDbType.VarChar).Value = userLoginModel.Username;
                    sqlCommand.Parameters.Add("@Password", SqlDbType.VarChar).Value = userLoginModel.Password;
                    SqlDataReader sqlDataReader = sqlCommand.ExecuteReader();
                    DataTable dataTable = new DataTable();
                    dataTable.Load(sqlDataReader);
                    if (dataTable.Rows.Count > 0)
                    {
                        foreach (DataRow dr in dataTable.Rows)
                        {
                            HttpContext.Session.SetString("UserID", dr["UserID"].ToString());
                            HttpContext.Session.SetString("UserName", dr["UserName"].ToString());
                            HttpContext.Session.SetString("EmailAddress", dr["Email"].ToString());
                        }

                        return RedirectToAction("Index", "Index");
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "User is not found";
                        return RedirectToAction("Login", "User");
                    }
                }
            }
            catch (Exception e)
            {
                TempData["ErrorMessage"] = e.Message;
            }

            return RedirectToAction("Login");
        }

        public IActionResult Login()
        {
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "User");
        }
    }
}
