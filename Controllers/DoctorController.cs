using ClosedXML.Excel;
using HMS.Helplers;
using HMS.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;

namespace HMS.Controllers
{
    public class DoctorController : Controller
    {
        private readonly IConfiguration _configuration;

        public DoctorController(IConfiguration configuration)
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
            catch (SqlException)
            {
                ViewBag.ErrorMessage = "Error loading users due to database constraints or connectivity issues.";
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Unexpected error loading users: " + ex.Message;
            }
            return userList;
        }

        public IActionResult DoctorDelete(string enc_DoctorID)
        {
            if (string.IsNullOrEmpty(enc_DoctorID))
            {
                TempData["ErrorMessage"] = "Invalid Doctor ID.";
                return RedirectToAction("DoctorList");
            }

            try
            {
                int DoctorID = Convert.ToInt32(URL_Encryption.Decrypt(enc_DoctorID));
                string connectionString = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection connection = new SqlConnection(connectionString);
                connection.Open();
                using SqlCommand command = new SqlCommand("PR_Doctor_DeleteByID", connection);
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@DoctorID", SqlDbType.Int).Value = DoctorID;
                command.ExecuteNonQuery();

                TempData["SuccessMessage"] = "Doctor deleted successfully.";
            }
            catch (SqlException ex)
            {
                // key constraint exception number may vary per DB version, adjust accordingly
                if (ex.Number == 547)
                {
                    TempData["ErrorMessage"] = "Cannot delete this Doctor because it is linked with other records.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Database error while deleting doctor: " + ex.Message;
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Unexpected error: " + ex.Message;
            }
            return RedirectToAction("DoctorList");
        }

        public IActionResult DoctorList()
        {
            DataTable table = new DataTable();
            try
            {
                string connectionString = _configuration.GetConnectionString("DB_Strings");
                SqlConnection connection = new SqlConnection(connectionString);
                connection.Open();
                SqlCommand command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "PR_Doctor_SelectAll";
                using SqlDataReader reader = command.ExecuteReader();
                table.Load(reader);
            }
            catch (SqlException ex)
            {
                ViewBag.ErrorMessage = "Database error while loading doctors: " + ex.Message;
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Unexpected error while loading doctors: " + ex.Message;
            }
            return View(table);
        }

        public IActionResult DoctorAddEdit(string enc_DoctorID)
        {
            DoctorModels doctor = new DoctorModels();
            ViewBag.UserList = GetUsertUsingSelectAllUser();

            if (!string.IsNullOrEmpty(enc_DoctorID))
            {
                try
                {
                    int DoctorID = Convert.ToInt32(URL_Encryption.Decrypt(enc_DoctorID));
                    string connectionString = _configuration.GetConnectionString("DB_Strings");
                    using SqlConnection connection = new SqlConnection(connectionString);
                    connection.Open();

                    using SqlCommand command = new SqlCommand("PR_Doctor_SelectByID", connection);
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@DoctorID", DoctorID);

                    using SqlDataReader reader = command.ExecuteReader();
                    DataTable table = new DataTable();
                    table.Load(reader);

                    if (table.Rows.Count == 1)
                    {
                        DataRow row = table.Rows[0];
                        doctor.DoctorID = Convert.ToInt32(row["DoctorID"]);
                        doctor.Name = row["Name"].ToString();
                        doctor.Email = row["Email"].ToString();
                        doctor.Phone = row["Phone"].ToString();
                        doctor.Specialization = row["Specialization"].ToString();
                        doctor.Qualification = row["Qualification"].ToString();
                        doctor.UserID = Convert.ToInt32(row["UserID"]);
                    }
                    else
                    {
                        ViewBag.ErrorMessage = "Doctor not found.";
                    }
                }
                catch (SqlException ex)
                {
                    ViewBag.ErrorMessage = "Database error: " + ex.Message;
                }
                catch (Exception ex)
                {
                    ViewBag.ErrorMessage = "Unexpected error: " + ex.Message;
                }
            }

            return View(doctor);
        }

        [HttpPost]
        public IActionResult DoctorAddEdit(DoctorModels doctorModels)
        {
            ViewBag.UserList = GetUsertUsingSelectAllUser();

            if (!ModelState.IsValid)
            {
                return View(doctorModels);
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

                if (doctorModels.DoctorID > 0)
                {
                    command.CommandText = "PR_Doctor_UpdateByID";
                    command.Parameters.Add("@DoctorID", SqlDbType.Int).Value = doctorModels.DoctorID;
                }
                else
                {
                    command.CommandText = "PR_Doctor_Insert";
                }

                command.Parameters.Add("@UserID", SqlDbType.Int).Value = doctorModels.UserID;
                command.Parameters.Add("@Name", SqlDbType.VarChar).Value = doctorModels.Name;
                command.Parameters.Add("@Email", SqlDbType.VarChar).Value = doctorModels.Email;
                command.Parameters.Add("@Phone", SqlDbType.VarChar).Value = doctorModels.Phone;
                command.Parameters.Add("@Specialization", SqlDbType.VarChar).Value = doctorModels.Specialization;
                command.Parameters.Add("@Qualification", SqlDbType.VarChar).Value = doctorModels.Qualification;

                command.ExecuteNonQuery();

                TempData["SuccessMessage"] = doctorModels.DoctorID > 0
                    ? "Doctor updated successfully."
                    : "Doctor added successfully.";

                return RedirectToAction("DoctorList");
            }
            catch (SqlException ex)
            {
                ViewBag.ErrorMessage = "Database error: " + ex.Message;
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Unexpected error: " + ex.Message;
            }

            return View(doctorModels);
        }

        [HttpGet]
        public IActionResult ExportToExcel()
        {
            try
            {
                DataTable dt = RetrieveData("PR_Doctor_SelectAll");
                using (var workbook = new XLWorkbook())
                {
                    workbook.Worksheets.Add(dt, "Doctor");
                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        return File(
                            content,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            "Doctor.xlsx"
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error exporting data: " + ex.Message;
                return RedirectToAction("DoctorList");
            }
        }

        public DataTable RetrieveData(string SP, int? PKID = 0, string PKName = "")
        {
            DataTable dt = new DataTable();
            try
            {
                string connectionString = _configuration.GetConnectionString("DB_Strings");
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();
                using SqlCommand cmd = conn.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = SP;
                if (PKID != 0 && !string.IsNullOrEmpty(PKName))
                {
                    cmd.Parameters.AddWithValue("@" + PKName, PKID);
                }
                using SqlDataReader reader = cmd.ExecuteReader();
                dt.Load(reader);
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = "Database error: " + ex.Message;
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Unexpected error: " + ex.Message;
            }
            return dt;
        }
    }
}
