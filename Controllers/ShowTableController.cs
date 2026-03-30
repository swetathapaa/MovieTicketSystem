using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using YourAppNamespace.Data;
using YourAppNamespace.Models;

namespace YourAppNamespace.Controllers
{
    public class ShowTableController : Controller
    {
        private readonly OracleDbHelper _dbHelper;

        public ShowTableController(OracleDbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public IActionResult Index()
        {
            var dt = _dbHelper.GetDataTable(@"
                SELECT S.SHOWID, S.SHOWTIMING, S.SHOWDURATION, S.SHOWDATE,
                       H.HALLNAME, T.THEATERNAME, M.MOVIENAME,
                       TP.TICKETBASEPRICE, TP.TICKETPOLICYPRICE,
                       TP.IS_HOLIDAY, TP.IS_NEWRELEASE
                FROM SHOWTABLE S
                JOIN HALL H ON S.HALLID = H.HALLID
                JOIN THEATER T ON H.THEATERID = T.THEATERID
                JOIN MOVIE M ON S.MOVIEID = M.MOVIEID
                LEFT JOIN SHOWPOLICY SP ON SP.SHOWFK = S.SHOWID
                LEFT JOIN TICKETPOLICY TP ON TP.TICKETPOLICYID = SP.TICKETPOLICYFK
                ORDER BY S.SHOWDATE, S.SHOWTIMING");
            return View(dt);
        }

        private List<SelectListItem> GetHallDropdown()
        {
            var dt = _dbHelper.GetDataTable(@"
                SELECT H.HALLID, H.HALLNAME, T.THEATERNAME 
                FROM HALL H 
                JOIN THEATER T ON H.THEATERID = T.THEATERID 
                ORDER BY T.THEATERNAME, H.HALLNAME");
            var list = new List<SelectListItem>();
            foreach (System.Data.DataRow row in dt.Rows)
                list.Add(new SelectListItem
                {
                    Value = row["HALLID"].ToString(),
                    Text = $"{row["HALLNAME"]} — {row["THEATERNAME"]}"
                });
            return list;
        }

        private List<SelectListItem> GetMovieDropdown()
        {
            var dt = _dbHelper.GetDataTable("SELECT MOVIEID, MOVIENAME FROM MOVIE ORDER BY MOVIENAME");
            var list = new List<SelectListItem>();
            foreach (System.Data.DataRow row in dt.Rows)
                list.Add(new SelectListItem { Value = row["MOVIEID"].ToString(), Text = row["MOVIENAME"].ToString() });
            return list;
        }

        private List<SelectListItem> GetPolicyDropdown()
        {
            var dt = _dbHelper.GetDataTable(@"
                SELECT TICKETPOLICYID, TICKETBASEPRICE, TICKETPOLICYPRICE, 
                       TICKETPAYMENTPOLICY, IS_HOLIDAY, IS_NEWRELEASE 
                FROM TICKETPOLICY 
                ORDER BY TICKETPOLICYID");
            var list = new List<SelectListItem>();
            foreach (System.Data.DataRow row in dt.Rows)
            {
                var isHoliday    = Convert.ToInt32(row["IS_HOLIDAY"]) == 1;
                var isNewRelease = Convert.ToInt32(row["IS_NEWRELEASE"]) == 1;
                var tag = isHoliday    ? " [Holiday]" 
                        : isNewRelease ? " [New Release]" 
                        :               " [Standard]";
                list.Add(new SelectListItem
                {
                    Value = row["TICKETPOLICYID"].ToString(),
                    Text  = $"Policy {row["TICKETPOLICYID"]} — Base: Rs.{row["TICKETBASEPRICE"]} | Policy: Rs.{row["TICKETPOLICYPRICE"]} | {row["TICKETPAYMENTPOLICY"]}{tag}"
                });
            }
            return list;
        }

        public IActionResult Create()
        {
            ViewBag.Halls    = GetHallDropdown();
            ViewBag.Movies   = GetMovieDropdown();
            ViewBag.Policies = GetPolicyDropdown();
            return View();
        }

        [HttpPost]
        public IActionResult Create(ShowTableModel show, string showTimeOnly, int policyId)
        {
            if (!string.IsNullOrEmpty(showTimeOnly) && show.ShowDate.HasValue)
            {
                var dupCheck = _dbHelper.GetScalar<int>($@"
                    SELECT COUNT(*) FROM SHOWTABLE
                    WHERE HALLID = {show.HallId}
                    AND SHOWDATE = TO_DATE('{show.ShowDate:yyyy-MM-dd}', 'YYYY-MM-DD')
                    AND SHOWTIMING = TO_DATE('2000-01-01 {showTimeOnly}', 'YYYY-MM-DD HH24:MI')");
            
                if (dupCheck > 0)
                {
                    ViewBag.Halls    = GetHallDropdown();
                    ViewBag.Movies   = GetMovieDropdown();
                    ViewBag.Policies = GetPolicyDropdown();
                    ViewBag.ErrorMessage = "❌ A show is already scheduled in this hall at the same date and time.";
                    return View(show);
                }
            }

            var showDate = show.ShowDate.HasValue
                ? $"TO_DATE('{show.ShowDate:yyyy-MM-dd}', 'YYYY-MM-DD')"
                : "NULL";

            var showTiming = !string.IsNullOrEmpty(showTimeOnly)
                ? $"TO_DATE('2000-01-01 {showTimeOnly}', 'YYYY-MM-DD HH24:MI')"
                : "NULL";

            var showDuration = show.ShowDuration.HasValue ? show.ShowDuration.ToString() : "NULL";

            _dbHelper.ExecuteNonQuery($@"
                INSERT INTO SHOWTABLE (SHOWID, SHOWTIMING, SHOWDURATION, HALLID, MOVIEID, SHOWDATE)
                VALUES ({show.ShowId}, {showTiming}, {showDuration}, {show.HallId}, {show.MovieId}, {showDate})");

            _dbHelper.ExecuteNonQuery($@"
                INSERT INTO SHOWPOLICY (SHOWFK, TICKETPOLICYFK)
                VALUES ({show.ShowId}, {policyId})");

            return RedirectToAction("Index");
        }

        public IActionResult Edit(int id)
        {
            var dt = _dbHelper.GetDataTable($"SELECT * FROM SHOWTABLE WHERE SHOWID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var show = new ShowTableModel
            {
                ShowId       = Convert.ToInt32(row["SHOWID"]),
                ShowTiming   = row["SHOWTIMING"] == DBNull.Value ? null : Convert.ToDateTime(row["SHOWTIMING"]),
                ShowDuration = row["SHOWDURATION"] == DBNull.Value ? null : Convert.ToInt32(row["SHOWDURATION"]),
                HallId       = Convert.ToInt32(row["HALLID"]),
                MovieId      = Convert.ToInt32(row["MOVIEID"]),
                ShowDate     = row["SHOWDATE"] == DBNull.Value ? null : Convert.ToDateTime(row["SHOWDATE"])
            };

            var policyDt = _dbHelper.GetDataTable($"SELECT TICKETPOLICYFK FROM SHOWPOLICY WHERE SHOWFK = {id}");
            ViewBag.CurrentPolicyId = policyDt.Rows.Count > 0 ? policyDt.Rows[0]["TICKETPOLICYFK"].ToString() : "";
            ViewBag.Halls       = GetHallDropdown();
            ViewBag.Movies      = GetMovieDropdown();
            ViewBag.Policies    = GetPolicyDropdown();
            ViewBag.ShowTimeOnly = show.ShowTiming.HasValue ? show.ShowTiming.Value.ToString("HH:mm") : "";
            return View(show);
        }

        [HttpPost]
        public IActionResult Edit(ShowTableModel show, string showTimeOnly, int policyId)
        {
            if (!string.IsNullOrEmpty(showTimeOnly) && show.ShowDate.HasValue)
            {
                var dupCheck = _dbHelper.GetScalar<int>($@"
                    SELECT COUNT(*) FROM SHOWTABLE
                    WHERE HALLID = {show.HallId}
                    AND SHOWDATE = TO_DATE('{show.ShowDate:yyyy-MM-dd}', 'YYYY-MM-DD')
                    AND SHOWTIMING = TO_DATE('2000-01-01 {showTimeOnly}', 'YYYY-MM-DD HH24:MI')
                    AND SHOWID != {show.ShowId}");

                if (dupCheck > 0)
                {
                    ViewBag.Halls       = GetHallDropdown();
                    ViewBag.Movies      = GetMovieDropdown();
                    ViewBag.Policies    = GetPolicyDropdown();
                    ViewBag.ShowTimeOnly = showTimeOnly;
                    ViewBag.ErrorMessage = "❌ A show is already scheduled in this hall at the same date and time.";
                    return View(show);
                }
            }

            var showDate = show.ShowDate.HasValue
                ? $"TO_DATE('{show.ShowDate:yyyy-MM-dd}', 'YYYY-MM-DD')"
                : "NULL";

            var showTiming = !string.IsNullOrEmpty(showTimeOnly)
                ? $"TO_DATE('2000-01-01 {showTimeOnly}', 'YYYY-MM-DD HH24:MI')"
                : "NULL";

            var showDuration = show.ShowDuration.HasValue ? show.ShowDuration.ToString() : "NULL";

            _dbHelper.ExecuteNonQuery($@"
                UPDATE SHOWTABLE SET
                    SHOWTIMING   = {showTiming},
                    SHOWDURATION = {showDuration},
                    HALLID       = {show.HallId},
                    MOVIEID      = {show.MovieId},
                    SHOWDATE     = {showDate}
                WHERE SHOWID = {show.ShowId}");

            var existingPolicy = _dbHelper.GetScalar<int>(
                $"SELECT COUNT(*) FROM SHOWPOLICY WHERE SHOWFK = {show.ShowId}");

            if (existingPolicy > 0)
                _dbHelper.ExecuteNonQuery($@"
                    UPDATE SHOWPOLICY SET TICKETPOLICYFK = {policyId} WHERE SHOWFK = {show.ShowId}");
            else
                _dbHelper.ExecuteNonQuery($@"
                    INSERT INTO SHOWPOLICY (SHOWFK, TICKETPOLICYFK) VALUES ({show.ShowId}, {policyId})");

            return RedirectToAction("Index");
        }

        public IActionResult Delete(int id)
        {
            var dt = _dbHelper.GetDataTable($@"
                SELECT S.SHOWID, S.SHOWTIMING, S.SHOWDATE, S.SHOWDURATION,
                       H.HALLNAME, T.THEATERNAME, M.MOVIENAME
                FROM SHOWTABLE S
                JOIN HALL H ON S.HALLID = H.HALLID
                JOIN THEATER T ON H.THEATERID = T.THEATERID
                JOIN MOVIE M ON S.MOVIEID = M.MOVIEID
                WHERE S.SHOWID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var show = new ShowTableModel
            {
                ShowId       = Convert.ToInt32(row["SHOWID"]),
                ShowTiming   = row["SHOWTIMING"] == DBNull.Value ? null : Convert.ToDateTime(row["SHOWTIMING"]),
                ShowDate     = row["SHOWDATE"] == DBNull.Value ? null : Convert.ToDateTime(row["SHOWDATE"]),
                ShowDuration = row["SHOWDURATION"] == DBNull.Value ? null : Convert.ToInt32(row["SHOWDURATION"])
            };
            ViewBag.HallName    = row["HALLNAME"].ToString();
            ViewBag.TheaterName = row["THEATERNAME"].ToString();
            ViewBag.MovieName   = row["MOVIENAME"].ToString();
            return View(show);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            _dbHelper.ExecuteNonQuery($"DELETE FROM SHOWPOLICY WHERE SHOWFK = {id}");
            _dbHelper.ExecuteNonQuery($"DELETE FROM USERMOVIE WHERE SHOWFK = {id}");
            _dbHelper.ExecuteNonQuery($"DELETE FROM SHOWTABLE WHERE SHOWID = {id}");
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult GetMovieDuration(int movieId)
        {
            var duration = _dbHelper.GetScalar<int>($"SELECT MOVIEDURATION FROM MOVIE WHERE MOVIEID = {movieId}");
            return Json(new { duration });
        }
    }
}