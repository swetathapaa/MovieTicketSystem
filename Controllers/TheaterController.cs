using Microsoft.AspNetCore.Mvc;
using YourAppNamespace.Data;
using YourAppNamespace.Models;
using Oracle.ManagedDataAccess.Client;

namespace YourAppNamespace.Controllers
{
    public class TheaterController : Controller
    {
        private readonly OracleDbHelper _dbHelper;

        public TheaterController(OracleDbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public IActionResult Index()
        {
            var dt = _dbHelper.GetDataTable("SELECT * FROM THEATER ORDER BY THEATERID");
            return View(dt);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(TheaterModel theater)
        {
            if (theater.TheaterId == 0)
            {
                ViewBag.ErrorMessage = "❌ Theater ID is required.";
                return View(theater);
            }
            if (string.IsNullOrWhiteSpace(theater.TheaterName))
            {
                ViewBag.ErrorMessage = "❌ Theater name is required.";
                return View(theater);
            }
            if (theater.TheaterName.All(char.IsDigit))
            {
                ViewBag.ErrorMessage = "❌ Theater name cannot be numbers only. Please enter a valid name.";
                return View(theater);
            }
            if (string.IsNullOrWhiteSpace(theater.TheaterAddress))
            {
                ViewBag.ErrorMessage = "❌ Theater address is required.";
                return View(theater);
            }
            if (theater.TheaterAddress.All(char.IsDigit))
            {
                ViewBag.ErrorMessage = "❌ Theater address cannot be numbers only. Please enter a valid address.";
                return View(theater);
            }
            if (string.IsNullOrWhiteSpace(theater.TheaterCity))
            {
                ViewBag.ErrorMessage = "❌ Theater city is required.";
                return View(theater);
            }
            if (theater.TheaterCity.Any(char.IsDigit))
            {
                ViewBag.ErrorMessage = "❌ Theater city cannot contain numbers. Please enter a valid city name.";
                return View(theater);
            }

            try
            {
                var query = $@"INSERT INTO THEATER (THEATERID, THEATERNAME, THEATERADDRESS, THEATERCITY)
                               VALUES ({theater.TheaterId}, '{theater.TheaterName}', '{theater.TheaterAddress}', '{theater.TheaterCity}')";
                _dbHelper.ExecuteNonQuery(query);
                return RedirectToAction("Index");
            }
            catch (OracleException ex)
            {
                ViewBag.ErrorMessage = ex.Number switch
                {
                    1    => "❌ A theater with this ID already exists. Please use a different ID.",
                    1400 => "❌ A required field is missing.",
                    _    => $"❌ Database error: {ex.Message}"
                };
                return View(theater);
            }
        }

        public IActionResult Edit(int id)
        {
            var dt = _dbHelper.GetDataTable($"SELECT * FROM THEATER WHERE THEATERID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var theater = new TheaterModel
            {
                TheaterId      = Convert.ToInt32(row["THEATERID"]),
                TheaterName    = row["THEATERNAME"].ToString(),
                TheaterAddress = row["THEATERADDRESS"].ToString(),
                TheaterCity    = row["THEATERCITY"].ToString()
            };
            return View(theater);
        }

        [HttpPost]
        public IActionResult Edit(TheaterModel theater)
        {
            if (string.IsNullOrWhiteSpace(theater.TheaterName))
            {
                ViewBag.ErrorMessage = "❌ Theater name is required.";
                return View(theater);
            }
            if (theater.TheaterName.All(char.IsDigit))
            {
                ViewBag.ErrorMessage = "❌ Theater name cannot be numbers only. Please enter a valid name.";
                return View(theater);
            }
            if (string.IsNullOrWhiteSpace(theater.TheaterAddress))
            {
                ViewBag.ErrorMessage = "❌ Theater address is required.";
                return View(theater);
            }
            if (theater.TheaterAddress.All(char.IsDigit))
            {
                ViewBag.ErrorMessage = "❌ Theater address cannot be numbers only. Please enter a valid address.";
                return View(theater);
            }
            if (string.IsNullOrWhiteSpace(theater.TheaterCity))
            {
                ViewBag.ErrorMessage = "❌ Theater city is required.";
                return View(theater);
            }
            if (theater.TheaterCity.Any(char.IsDigit))
            {
                ViewBag.ErrorMessage = "❌ Theater city cannot contain numbers. Please enter a valid city name.";
                return View(theater);
            }

            try
            {
                var query = $@"UPDATE THEATER SET
                                THEATERNAME    = '{theater.TheaterName}',
                                THEATERADDRESS = '{theater.TheaterAddress}',
                                THEATERCITY    = '{theater.TheaterCity}'
                               WHERE THEATERID = {theater.TheaterId}";
                _dbHelper.ExecuteNonQuery(query);
                return RedirectToAction("Index");
            }
            catch (OracleException ex)
            {
                ViewBag.ErrorMessage = $"❌ Could not update theater: {ex.Message}";
                return View(theater);
            }
        }

        public IActionResult Delete(int id)
        {
            var dt = _dbHelper.GetDataTable($"SELECT * FROM THEATER WHERE THEATERID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var theater = new TheaterModel
            {
                TheaterId      = Convert.ToInt32(row["THEATERID"]),
                TheaterName    = row["THEATERNAME"].ToString(),
                TheaterAddress = row["THEATERADDRESS"].ToString(),
                TheaterCity    = row["THEATERCITY"].ToString()
            };
            return View(theater);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            try
            {
                _dbHelper.ExecuteNonQuery($"DELETE FROM USERMOVIE WHERE THEATERFK = {id}");
                _dbHelper.ExecuteNonQuery($"DELETE FROM SHOWPOLICY WHERE SHOWFK IN (SELECT SHOWID FROM SHOWTABLE WHERE HALLID IN (SELECT HALLID FROM HALL WHERE THEATERID = {id}))");
                _dbHelper.ExecuteNonQuery($"DELETE FROM SHOWTABLE WHERE HALLID IN (SELECT HALLID FROM HALL WHERE THEATERID = {id})");
                _dbHelper.ExecuteNonQuery($"DELETE FROM HALL WHERE THEATERID = {id}");
                _dbHelper.ExecuteNonQuery($"DELETE FROM THEATER WHERE THEATERID = {id}");
                return RedirectToAction("Index");
            }
            catch (OracleException ex)
            {
                var theater = new TheaterModel { TheaterId = id };
                ViewBag.ErrorMessage = ex.Number == 2292
                    ? "❌ This theater has existing records and cannot be deleted."
                    : $"❌ Could not delete theater: {ex.Message}";
                return View("Delete", theater);
            }
        }
    }
}