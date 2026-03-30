using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using YourAppNamespace.Data;
using YourAppNamespace.Models;

namespace YourAppNamespace.Controllers
{
    public class TicketController : Controller
    {
        private readonly OracleDbHelper _dbHelper;

        public TicketController(OracleDbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public IActionResult Index()
        {
            var dt = _dbHelper.GetDataTable(@"
                SELECT T.TICKETID, T.TICKETSTATUS, T.TICKETBOOKINGTIME, 
                       T.TICKETPURCHASETIME, T.PRICEPAID, T.SEATNO,
                       U.USERNAME, M.MOVIENAME
                FROM TICKET T
                LEFT JOIN USERMOVIE UM ON UM.TICKETFK = T.TICKETID
                LEFT JOIN ""User"" U ON U.USERID = UM.USER1FK
                LEFT JOIN MOVIE M ON M.MOVIEID = UM.MOVIEFK
                ORDER BY T.TICKETID");

            var autoCancelCount = _dbHelper.GetScalar<int>(@"
                SELECT COUNT(*) FROM CANCELLATION
                WHERE CANCELLATIONREASON = 'Auto cancelled: not purchased within one hour of showtime'
                AND CANCELLATIONTIME >= SYSDATE - 1");

            ViewBag.AutoCancelCount = autoCancelCount;
            return View(dt);
        }

        public IActionResult Create()
        {
            ViewBag.Users    = GetUserDropdown();
            ViewBag.Movies   = GetMovieDropdown();
            ViewBag.Statuses = GetStatusList();
            return View();
        }

        [HttpGet]
        public IActionResult GetShowsByMovie(int movieId)
        {
            try
            {
                var dt = _dbHelper.GetDataTable($@"
                    SELECT S.SHOWID, S.SHOWDATE, S.SHOWTIMING, 
                           H.HALLNAME, T.THEATERNAME, H.HALLCAPACITY
                    FROM SHOWTABLE S
                    JOIN HALL H ON S.HALLID = H.HALLID
                    JOIN THEATER T ON H.THEATERID = T.THEATERID
                    WHERE S.MOVIEID = {movieId}
                    ORDER BY S.SHOWDATE");

                var shows = new List<object>();
                foreach (System.Data.DataRow row in dt.Rows)
                {
                    var showDate    = row["SHOWDATE"] == DBNull.Value ? "-" : Convert.ToDateTime(row["SHOWDATE"]).ToString("yyyy-MM-dd");
                    var showTime    = row["SHOWTIMING"] == DBNull.Value ? "-" : Convert.ToDateTime(row["SHOWTIMING"]).ToString("HH:mm");
                    var capacity    = Convert.ToInt32(row["HALLCAPACITY"]);
                    var showId      = row["SHOWID"].ToString();

                    var bookedCount = _dbHelper.GetScalar<int>($@"
                        SELECT COUNT(*) FROM TICKET T
                        JOIN USERMOVIE UM ON UM.TICKETFK = T.TICKETID
                        WHERE UM.SHOWFK = {showId}
                        AND T.TICKETSTATUS != 'Cancelled'");

                    var available = capacity - bookedCount;

                    shows.Add(new
                    {
                        showId    = showId,
                        capacity  = capacity,
                        available = available,
                        display   = $"{showDate} {showTime} | {row["HALLNAME"]} | {row["THEATERNAME"]} | Capacity: {capacity} | Available: {available}"
                    });
                }
                return Json(shows);
            }
            catch
            {
                return Json(new List<object>());
            }
        }

        [HttpGet]
        public IActionResult GetPolicyByShow(int showId)
        {
            try
            {
                var dt = _dbHelper.GetDataTable($@"
                    SELECT TP.TICKETBASEPRICE, TP.TICKETPOLICYPRICE,
                           TP.IS_HOLIDAY, TP.IS_NEWRELEASE, TP.TICKETPAYMENTPOLICY
                    FROM SHOWPOLICY SP
                    JOIN TICKETPOLICY TP ON TP.TICKETPOLICYID = SP.TICKETPOLICYFK
                    WHERE SP.SHOWFK = {showId}");

                if (dt.Rows.Count == 0)
                    return Json(new { found = false, price = 0, policyInfo = "No policy found for this show — price set to 0" });

                var row          = dt.Rows[0];
                var isHoliday    = Convert.ToInt32(row["IS_HOLIDAY"]) == 1;
                var isNewRelease = Convert.ToInt32(row["IS_NEWRELEASE"]) == 1;
                var price        = (isHoliday || isNewRelease)
                    ? Convert.ToDecimal(row["TICKETPOLICYPRICE"])
                    : Convert.ToDecimal(row["TICKETBASEPRICE"]);

                var reason = isHoliday    ? "Holiday pricing applied"
                           : isNewRelease ? "New release pricing applied"
                           :               "Standard pricing applied";

                return Json(new {
                    found         = true,
                    price         = price,
                    policyInfo    = reason,
                    paymentPolicy = row["TICKETPAYMENTPOLICY"].ToString()
                });
            }
            catch
            {
                return Json(new { found = false, price = 0, policyInfo = "Error loading policy" });
            }
        }

        [HttpPost]
        public IActionResult Create(string seatNos, decimal pricePaid,
                                    string ticketStatus, int userId, int showId)
        {
            try
            {
                var showDt = _dbHelper.GetDataTable($"SELECT * FROM SHOWTABLE WHERE SHOWID = {showId}");
                if (showDt.Rows.Count == 0) return RedirectToAction("Index");

                var showRow   = showDt.Rows[0];
                var hallId    = showRow["HALLID"];
                var movieId   = showRow["MOVIEID"];
                var hallDt    = _dbHelper.GetDataTable($"SELECT THEATERID, HALLCAPACITY FROM HALL WHERE HALLID = {hallId}");
                var theaterId = hallDt.Rows[0]["THEATERID"];
                var capacity  = Convert.ToInt32(hallDt.Rows[0]["HALLCAPACITY"]);

                var seats = seatNos.Split(',').Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();

                // Check capacity
                var bookedCount = _dbHelper.GetScalar<int>($@"
                    SELECT COUNT(*) FROM TICKET T
                    JOIN USERMOVIE UM ON UM.TICKETFK = T.TICKETID
                    WHERE UM.SHOWFK = {showId}
                    AND T.TICKETSTATUS != 'Cancelled'");

                var available = capacity - bookedCount;

                if (seats.Count > available)
                {
                    ViewBag.Users        = GetUserDropdown();
                    ViewBag.Movies       = GetMovieDropdown();
                    ViewBag.Statuses     = GetStatusList();
                    ViewBag.ErrorMessage = $"❌ Not enough seats available. You are trying to book {seats.Count} seat(s) but only {available} seat(s) are available for this show.";
                    return View();
                }

                // // Check for duplicate seats in the same show
                var alreadyTaken = new List<string>();
                foreach (var seat in seats)
                {
                    var seatTaken = _dbHelper.GetScalar<int>($@"
                        SELECT COUNT(*) FROM TICKET T
                        JOIN USERMOVIE UM ON UM.TICKETFK = T.TICKETID
                        WHERE UM.SHOWFK = {showId}
                        AND T.SEATNO = '{seat}'
                        AND T.TICKETSTATUS != 'Cancelled'");
                
                    if (seatTaken > 0)
                        alreadyTaken.Add(seat);
                }
                
                if (alreadyTaken.Count > 0)
                {
                    ViewBag.Users        = GetUserDropdown();
                    ViewBag.Movies       = GetMovieDropdown();
                    ViewBag.Statuses     = GetStatusList();
                    ViewBag.ErrorMessage = $"❌ The following seat(s) are already booked for this show: {string.Join(", ", alreadyTaken)}. Please choose different seats.";
                    return View();
                }

                // Auto generate next ticket ID
                int nextTicketId = _dbHelper.GetScalar<int>("SELECT NVL(MAX(TICKETID), 0) + 1 FROM TICKET");

                foreach (var seat in seats)
                {
                    var purchaseTime = ticketStatus == "Paid"
                        ? "SYSTIMESTAMP AT TIME ZONE 'Asia/Kathmandu'"
                        : "NULL";

                    _dbHelper.ExecuteNonQuery($@"
                        INSERT INTO TICKET (TICKETID, TICKETSTATUS, TICKETBOOKINGTIME, TICKETPURCHASETIME, PRICEPAID, SEATNO)
                        VALUES ({nextTicketId}, '{ticketStatus}', SYSTIMESTAMP AT TIME ZONE 'Asia/Kathmandu', {purchaseTime}, {pricePaid}, '{seat}')");

                    _dbHelper.ExecuteNonQuery($@"
                        INSERT INTO USERMOVIE (USER1FK, MOVIEFK, THEATERFK, HALLFK, TICKETFK, SHOWFK)
                        VALUES ({userId}, {movieId}, {theaterId}, {hallId}, {nextTicketId}, {showId})");

                    nextTicketId++;
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ViewBag.Users        = GetUserDropdown();
                ViewBag.Movies       = GetMovieDropdown();
                ViewBag.Statuses     = GetStatusList();
                ViewBag.ErrorMessage = "An error occurred: " + ex.Message;
                return View();
            }
        }

        public IActionResult Edit(int id)
        {
            var dt = _dbHelper.GetDataTable($@"
                SELECT T.TICKETID, T.TICKETSTATUS, T.TICKETBOOKINGTIME,
                       T.TICKETPURCHASETIME, T.PRICEPAID, T.SEATNO,
                       U.USERNAME
                FROM TICKET T
                LEFT JOIN USERMOVIE UM ON UM.TICKETFK = T.TICKETID
                LEFT JOIN ""User"" U ON U.USERID = UM.USER1FK
                WHERE T.TICKETID = {id}");

            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];

            var ticket = new TicketModel
            {
                TicketId           = Convert.ToInt32(row["TICKETID"]),
                TicketStatus       = row["TICKETSTATUS"].ToString(),
                TicketBookingTime  = row["TICKETBOOKINGTIME"] == DBNull.Value ? null : Convert.ToDateTime(row["TICKETBOOKINGTIME"]),
                TicketPurchaseTime = row["TICKETPURCHASETIME"] == DBNull.Value ? null : Convert.ToDateTime(row["TICKETPURCHASETIME"]),
                PricePaid          = row["PRICEPAID"] == DBNull.Value ? null : Convert.ToDecimal(row["PRICEPAID"]),
                SeatNo             = row["SEATNO"].ToString(),
                UserName           = row["USERNAME"] == DBNull.Value ? "Unknown" : row["USERNAME"].ToString()
            };

            ViewBag.Statuses = GetStatusList();
            return View(ticket);
        }

        [HttpPost]
        public IActionResult Edit(TicketModel ticket, string? cancellationReason)
        {
            var existingDt      = _dbHelper.GetDataTable($"SELECT TICKETBOOKINGTIME, TICKETSTATUS FROM TICKET WHERE TICKETID = {ticket.TicketId}");
            var existingRow     = existingDt.Rows[0];
            var existingStatus  = existingRow["TICKETSTATUS"].ToString();
            var existingBooking = existingRow["TICKETBOOKINGTIME"];

            var bookingTime = existingBooking == DBNull.Value
                ? "SYSTIMESTAMP AT TIME ZONE 'Asia/Kathmandu'"
                : $"TO_TIMESTAMP('{Convert.ToDateTime(existingBooking):yyyy-MM-dd HH:mm:ss}', 'YYYY-MM-DD HH24:MI:SS')";

            string purchaseTime;
            if (ticket.TicketStatus == "Paid" && existingStatus != "Paid")
                purchaseTime = "SYSTIMESTAMP AT TIME ZONE 'Asia/Kathmandu'";
            else if (ticket.TicketStatus == "Paid" && existingStatus == "Paid")
                purchaseTime = ticket.TicketPurchaseTime.HasValue
                    ? $"TO_TIMESTAMP('{ticket.TicketPurchaseTime:yyyy-MM-dd HH:mm:ss}', 'YYYY-MM-DD HH24:MI:SS')"
                    : "SYSTIMESTAMP AT TIME ZONE 'Asia/Kathmandu'";
            else
                purchaseTime = "NULL";

            if (ticket.TicketStatus == "Cancelled")
            {
                var existing = _dbHelper.GetScalar<int>(
                    $"SELECT COUNT(*) FROM CANCELLATION WHERE TID = {ticket.TicketId}");

                if (existing == 0)
                {
                    var maxId             = _dbHelper.GetScalar<int>("SELECT NVL(MAX(CANCELLATIONID), 0) FROM CANCELLATION");
                    var newCancellationId = maxId + 1;
                    var reason            = string.IsNullOrWhiteSpace(cancellationReason)
                        ? "No reason provided"
                        : cancellationReason.Replace("'", "''");

                    _dbHelper.ExecuteNonQuery($@"
                        INSERT INTO CANCELLATION (CANCELLATIONID, TID, CANCELLATIONTIME, CANCELLATIONREASON)
                        VALUES ({newCancellationId}, {ticket.TicketId}, SYSTIMESTAMP AT TIME ZONE 'Asia/Kathmandu', '{reason}')");
                }
            }

            _dbHelper.ExecuteNonQuery($@"
                UPDATE TICKET SET
                    TICKETSTATUS       = '{ticket.TicketStatus}',
                    TICKETBOOKINGTIME  = {bookingTime},
                    TICKETPURCHASETIME = {purchaseTime},
                    PRICEPAID          = {ticket.PricePaid},
                    SEATNO             = '{ticket.SeatNo}'
                WHERE TICKETID = {ticket.TicketId}");

            return RedirectToAction("Index");
        }

        public IActionResult Delete(int id)
        {
            var dt = _dbHelper.GetDataTable($"SELECT * FROM TICKET WHERE TICKETID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var ticket = new TicketModel
            {
                TicketId     = Convert.ToInt32(row["TICKETID"]),
                TicketStatus = row["TICKETSTATUS"].ToString(),
                PricePaid    = row["PRICEPAID"] == DBNull.Value ? null : Convert.ToDecimal(row["PRICEPAID"]),
                SeatNo       = row["SEATNO"].ToString()
            };
            return View(ticket);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            _dbHelper.ExecuteNonQuery($"DELETE FROM USERMOVIE WHERE TICKETFK = {id}");
            _dbHelper.ExecuteNonQuery($"DELETE FROM CANCELLATION WHERE TID = {id}");
            _dbHelper.ExecuteNonQuery($"DELETE FROM TICKET WHERE TICKETID = {id}");
            return RedirectToAction("Index");
        }

        private List<SelectListItem> GetUserDropdown()
        {
            var dt = _dbHelper.GetDataTable("SELECT USERID, USERNAME FROM \"User\" ORDER BY USERNAME");
            var list = new List<SelectListItem>();
            foreach (System.Data.DataRow row in dt.Rows)
                list.Add(new SelectListItem { Value = row["USERID"].ToString(), Text = row["USERNAME"].ToString() });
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

        private List<SelectListItem> GetStatusList()
        {
            return new List<SelectListItem>
            {
                new SelectListItem { Value = "Booked",    Text = "Booked" },
                new SelectListItem { Value = "Paid",      Text = "Paid" },
                new SelectListItem { Value = "Cancelled", Text = "Cancelled" }
            };
        }
    }
}