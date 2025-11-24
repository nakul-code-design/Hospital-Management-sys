using HMS.Models;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;

namespace HMS.Controllers
{
    public class IndexController : Controller
    {
        private readonly IConfiguration _configuration;

        public IndexController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            var model = new IndexModel();

            string connectionString = _configuration.GetConnectionString("DB_Strings");

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("PR_Count", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    con.Open();
                    SqlDataReader reader = cmd.ExecuteReader();

                    if (reader.Read())
                    {
                        model.TotalUsers = Convert.ToInt32(reader["TotalUsers"]);
                        model.TotalDoctors = Convert.ToInt32(reader["TotalDoctors"]);
                        model.TotalPatients = Convert.ToInt32(reader["TotalPatients"]);
                        model.TotalAppointments = Convert.ToInt32(reader["TotalAppointments"]);
                        model.TotalDepartments = Convert.ToInt32(reader["TotalDepartments"]);
                    }
                }
            }

            return View(model);
        }
    }
}
