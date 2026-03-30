using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using YourAppNamespace.Data;
using YourAppNamespace.Models;

namespace YourAppNamespace.Controllers
{
    public class HallController : Controller
    {
        private readonly OracleDbHelper _dbHelper;

        public HallController(OracleDbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public IActionResult Index()
        {
            var dt = _dbHelper.GetDataTable(@"
                SELECT H.HALLID, H.HALLNAME, H.HALLCAPACITY, H.THEATERID, T.THEATERNAME
                FROM HALL H
                JOIN THEATER T ON H.THEATERID = T.THEATERID
                ORDER BY H.HALLID");
            return View(dt);
        }

        private List<SelectListItem> GetTheaterDropdown()
        {
            var dt = _dbHelper.GetDataTable("SELECT THEATERID, THEATERNAME FROM THEATER ORDER BY THEATERNAME");
            var list = new List<SelectListItem>();
            foreach (System.Data.DataRow row in dt.Rows)
                list.Add(new SelectListItem { Value = row["THEATERID"].ToString(), Text = row["THEATERNAME"].ToString() });
            return list;
        }

        public IActionResult Create()
        {
            ViewBag.Theaters = GetTheaterDropdown();
            return View();
        }

        [HttpPost]
        public IActionResult Create(HallModel hall)
        {
            if (hall.HallId == 0 ||
                string.IsNullOrWhiteSpace(hall.HallName) ||
                hall.HallCapacity == null ||
                hall.TheaterId == 0)
            {
                ViewBag.Theaters     = GetTheaterDropdown();
                ViewBag.ErrorMessage = "❌ All fields are required. Please fill in every field before saving.";
                return View(hall);
            }

            var dupCheck = _dbHelper.GetScalar<int>($"SELECT COUNT(*) FROM HALL WHERE HALLID = {hall.HallId}");
            if (dupCheck > 0)
            {
                ViewBag.Theaters     = GetTheaterDropdown();
                ViewBag.ErrorMessage = $"❌ Hall ID {hall.HallId} already exists. Please use a different ID.";
                return View(hall);
            }

            var query = $@"INSERT INTO HALL (HALLID, HALLNAME, HALLCAPACITY, THEATERID)
                           VALUES ({hall.HallId}, '{hall.HallName}', {hall.HallCapacity}, {hall.TheaterId})";
            _dbHelper.ExecuteNonQuery(query);
            return RedirectToAction("Index");
        }

        public IActionResult Edit(int id)
        {
            var dt = _dbHelper.GetDataTable($"SELECT * FROM HALL WHERE HALLID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var hall = new HallModel
            {
                HallId       = Convert.ToInt32(row["HALLID"]),
                HallName     = row["HALLNAME"].ToString(),
                HallCapacity = row["HALLCAPACITY"] == DBNull.Value ? null : Convert.ToInt32(row["HALLCAPACITY"]),
                TheaterId    = Convert.ToInt32(row["THEATERID"])
            };
            ViewBag.Theaters = GetTheaterDropdown();
            return View(hall);
        }

        [HttpPost]
        public IActionResult Edit(HallModel hall)
        {
            if (string.IsNullOrWhiteSpace(hall.HallName) ||
                hall.HallCapacity == null ||
                hall.TheaterId == 0)
            {
                ViewBag.Theaters     = GetTheaterDropdown();
                ViewBag.ErrorMessage = "❌ All fields are required. Please fill in every field before saving.";
                return View(hall);
            }

            var query = $@"UPDATE HALL SET
                            HALLNAME     = '{hall.HallName}',
                            HALLCAPACITY = {hall.HallCapacity},
                            THEATERID    = {hall.TheaterId}
                           WHERE HALLID  = {hall.HallId}";
            _dbHelper.ExecuteNonQuery(query);
            return RedirectToAction("Index");
        }

        public IActionResult Delete(int id)
        {
            var dt = _dbHelper.GetDataTable($@"
                SELECT H.HALLID, H.HALLNAME, H.HALLCAPACITY, T.THEATERNAME
                FROM HALL H JOIN THEATER T ON H.THEATERID = T.THEATERID
                WHERE H.HALLID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var hall = new HallModel
            {
                HallId       = Convert.ToInt32(row["HALLID"]),
                HallName     = row["HALLNAME"].ToString(),
                HallCapacity = row["HALLCAPACITY"] == DBNull.Value ? null : Convert.ToInt32(row["HALLCAPACITY"]),
                TheaterId    = 0
            };
            ViewBag.TheaterName = row["THEATERNAME"].ToString();
            return View(hall);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            _dbHelper.ExecuteNonQuery($"DELETE FROM USERMOVIE WHERE HALLFK = {id}");
            _dbHelper.ExecuteNonQuery($"DELETE FROM SHOWPOLICY WHERE SHOWFK IN (SELECT SHOWID FROM SHOWTABLE WHERE HALLID = {id})");
            _dbHelper.ExecuteNonQuery($"DELETE FROM SHOWTABLE WHERE HALLID = {id}");
            _dbHelper.ExecuteNonQuery($"DELETE FROM HALL WHERE HALLID = {id}");
            return RedirectToAction("Index");
        }
    }
}