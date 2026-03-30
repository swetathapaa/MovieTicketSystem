using Microsoft.AspNetCore.Mvc;
using YourAppNamespace.Data;
using YourAppNamespace.Models;
using Oracle.ManagedDataAccess.Client;

namespace YourAppNamespace.Controllers
{
    public class UserController : Controller
    {
        private readonly OracleDbHelper _dbHelper;

        public UserController(OracleDbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public IActionResult Index()
        {
            var dt = _dbHelper.GetDataTable("SELECT USERID, USERNAME, USERADDRESS, USEREMAIL FROM \"User\" ORDER BY USERID");
            return View(dt);
        }

        public IActionResult Create()
        {
            
            return View();
        }

        
        [HttpPost]
        public IActionResult Create(UserModel user)
        {
            if (string.IsNullOrWhiteSpace(user.UserName))
            {
                ViewBag.ErrorMessage = "❌ User name is required.";
                return View(user);
            }

            try
            {
                var query = $@"INSERT INTO ""User"" (USERID, USERNAME, USERADDRESS, USEREMAIL, USERPASSWORD)
                       VALUES ({user.UserId}, '{user.UserName}', '{user.UserAddress}', '{user.UserEmail}', '{user.UserPassword}')";
                _dbHelper.ExecuteNonQuery(query);
                return RedirectToAction("Index");
            }
            catch (OracleException ex)
            {
                ViewBag.ErrorMessage = ex.Number switch
                {
                    1    => "❌ A user with this ID already exists. Please use a different User ID.",
                    1400 => "❌ User name is required and cannot be empty.",
                    _    => $"❌ Database error: {ex.Message}"
                };
                return View(user);
            }
        }

        public IActionResult Edit(int id)
        {
            var dt = _dbHelper.GetDataTable($"SELECT * FROM \"User\" WHERE USERID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var user = new UserModel
            {
                UserId       = Convert.ToInt32(row["USERID"]),
                UserName     = row["USERNAME"].ToString(),
                UserAddress  = row["USERADDRESS"].ToString(),
                UserEmail    = row["USEREMAIL"].ToString(),
                UserPassword = row["USERPASSWORD"].ToString()
            };
            return View(user);
        }

        [HttpPost]
        public IActionResult Edit(UserModel user)
        {
            try
            {
                var query = $@"UPDATE ""User"" SET 
                                USERNAME    = '{user.UserName}',
                                USERADDRESS = '{user.UserAddress}',
                                USEREMAIL   = '{user.UserEmail}',
                                USERPASSWORD = '{user.UserPassword}'
                               WHERE USERID = {user.UserId}";
                _dbHelper.ExecuteNonQuery(query);
                return RedirectToAction("Index");
            }
            catch (OracleException ex)
            {
                ViewBag.ErrorMessage = $"❌ Could not update user: {ex.Message}";
                return View(user);
            }
        }

        public IActionResult Delete(int id)
        {
            var dt = _dbHelper.GetDataTable($"SELECT * FROM \"User\" WHERE USERID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var user = new UserModel
            {
                UserId      = Convert.ToInt32(row["USERID"]),
                UserName    = row["USERNAME"].ToString(),
                UserAddress = row["USERADDRESS"].ToString(),
                UserEmail   = row["USEREMAIL"].ToString()
            };
            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            try
            {
                _dbHelper.ExecuteNonQuery($"DELETE FROM USERMOVIE WHERE USER1FK = {id}");
                _dbHelper.ExecuteNonQuery($"DELETE FROM \"User\" WHERE USERID = {id}");
                return RedirectToAction("Index");
            }
            catch (OracleException ex)
            {
                // ORA-02292 = child records exist, can't delete
                var user = new UserModel { UserId = id };
                ViewBag.ErrorMessage = ex.Number == 2292
                    ? "❌ This user has existing ticket records and cannot be deleted."
                    : $"❌ Could not delete user: {ex.Message}";
                return View("Delete", user);
            }
        }
    }
}