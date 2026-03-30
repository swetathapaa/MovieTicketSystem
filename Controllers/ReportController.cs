using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using YourAppNamespace.Data;

namespace YourAppNamespace.Controllers
{
    public class ReportController : Controller
    {
        private readonly OracleDbHelper _dbHelper;

        public ReportController(OracleDbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        // ==================== USER TICKET ====================
        public IActionResult UserTicket()
        {
            ViewBag.Users = GetUserDropdown();
            return View();
        }

        [HttpPost]
        public IActionResult UserTicket(int userId)
        {
            ViewBag.Users        = GetUserDropdown();
            ViewBag.SelectedUser = userId;

            var query = $@"
                SELECT 
                    U.USERNAME,
                    U.USEREMAIL,
                    M.MOVIENAME,
                    S.SHOWDATE,
                    S.SHOWTIMING,
                    T.SEATNO,
                    T.PRICEPAID,
                    T.TICKETSTATUS,
                    T.TICKETBOOKINGTIME,
                    T.TICKETPURCHASETIME
                FROM ""User"" U
                JOIN USERMOVIE UM ON U.USERID = UM.USER1FK
                JOIN TICKET T ON UM.TICKETFK = T.TICKETID
                JOIN SHOWTABLE S ON UM.SHOWFK = S.SHOWID
                JOIN MOVIE M ON S.MOVIEID = M.MOVIEID
                WHERE U.USERID = {userId}
                ORDER BY T.TICKETBOOKINGTIME DESC";

            var dt = _dbHelper.GetDataTable(query);
            return View(dt);
        }

        // ==================== THEATER CITY HALL MOVIE ====================
        public IActionResult TheaterMovies()
        {
            ViewBag.Theaters = GetTheaterDropdown();
            return View();
        }

        [HttpPost]
        public IActionResult TheaterMovies(int theaterId)
        {
            ViewBag.Theaters        = GetTheaterDropdown();
            ViewBag.SelectedTheater = theaterId;

            var query = $@"
                SELECT 
                    T.THEATERNAME,
                    T.THEATERCITY,
                    H.HALLNAME,
                    H.HALLCAPACITY,
                    M.MOVIENAME,
                    M.MOVIEGENRE,
                    M.MOVIELANGUAGE,
                    S.SHOWDATE,
                    S.SHOWTIMING,
                    S.SHOWDURATION
                FROM THEATER T
                JOIN HALL H ON T.THEATERID = H.THEATERID
                JOIN SHOWTABLE S ON H.HALLID = S.HALLID
                JOIN MOVIE M ON S.MOVIEID = M.MOVIEID
                WHERE T.THEATERID = {theaterId}
                ORDER BY S.SHOWDATE, S.SHOWTIMING";

            var dt = _dbHelper.GetDataTable(query);
            return View(dt);
        }

        // ==================== MOVIE OCCUPANCY ====================
        public IActionResult MovieOccupancy()
        {
            ViewBag.Movies = GetMovieDropdown();
            return View();
        }

        [HttpPost]
        public IActionResult MovieOccupancy(int movieId)
        {
            ViewBag.Movies        = GetMovieDropdown();
            ViewBag.SelectedMovie = movieId;

            var query = $@"
                SELECT * FROM (
                    SELECT 
                        T.THEATERNAME,
                        T.THEATERCITY,
                        H.HALLNAME,
                        H.HALLCAPACITY,
                        COUNT(TK.TICKETID) AS TICKETSSOLD,
                        ROUND((COUNT(TK.TICKETID) / H.HALLCAPACITY) * 100, 2) AS OCCUPANCYPCT
                    FROM THEATER T
                    JOIN HALL H ON T.THEATERID = H.THEATERID
                    JOIN SHOWTABLE S ON H.HALLID = S.HALLID
                    JOIN USERMOVIE UM ON S.SHOWID = UM.SHOWFK
                    JOIN TICKET TK ON UM.TICKETFK = TK.TICKETID
                    WHERE S.MOVIEID = {movieId}
                    AND TK.TICKETSTATUS = 'Paid'
                    GROUP BY T.THEATERNAME, T.THEATERCITY, H.HALLNAME, H.HALLCAPACITY
                    ORDER BY OCCUPANCYPCT DESC
                ) WHERE ROWNUM <= 3";

            var dt = _dbHelper.GetDataTable(query);
            return View(dt);
        }

        // ==================== CANCELLATION REPORT ====================
        public IActionResult CancellationReport()
        {
            var dt = _dbHelper.GetDataTable(@"
                SELECT
                    C.CANCELLATIONID,
                    C.TID,
                    C.CANCELLATIONTIME,
                    C.CANCELLATIONREASON,
                    U.USERNAME,
                    M.MOVIENAME,
                    S.SHOWDATE,
                    S.SHOWTIMING,
                    T.SEATNO,
                    T.PRICEPAID
                FROM CANCELLATION C
                JOIN TICKET T ON C.TID = T.TICKETID
                LEFT JOIN USERMOVIE UM ON UM.TICKETFK = T.TICKETID
                LEFT JOIN ""User"" U ON U.USERID = UM.USER1FK
                LEFT JOIN MOVIE M ON M.MOVIEID = UM.MOVIEFK
                LEFT JOIN SHOWTABLE S ON S.SHOWID = UM.SHOWFK
                ORDER BY C.CANCELLATIONTIME DESC");

            return View(dt);
        }

        // ==================== DROPDOWNS ====================
        private List<SelectListItem> GetUserDropdown()
        {
            var dt   = _dbHelper.GetDataTable("SELECT USERID, USERNAME FROM \"User\" ORDER BY USERNAME");
            var list = new List<SelectListItem>();
            foreach (System.Data.DataRow row in dt.Rows)
                list.Add(new SelectListItem { Value = row["USERID"].ToString(), Text = row["USERNAME"].ToString() });
            return list;
        }

        private List<SelectListItem> GetTheaterDropdown()
        {
            var dt   = _dbHelper.GetDataTable("SELECT THEATERID, THEATERNAME, THEATERCITY FROM THEATER ORDER BY THEATERNAME");
            var list = new List<SelectListItem>();
            foreach (System.Data.DataRow row in dt.Rows)
                list.Add(new SelectListItem { Value = row["THEATERID"].ToString(), Text = $"{row["THEATERNAME"]} - {row["THEATERCITY"]}" });
            return list;
        }

        private List<SelectListItem> GetMovieDropdown()
        {
            var dt   = _dbHelper.GetDataTable("SELECT MOVIEID, MOVIENAME FROM MOVIE ORDER BY MOVIENAME");
            var list = new List<SelectListItem>();
            foreach (System.Data.DataRow row in dt.Rows)
                list.Add(new SelectListItem { Value = row["MOVIEID"].ToString(), Text = row["MOVIENAME"].ToString() });
            return list;
        }
    }
}