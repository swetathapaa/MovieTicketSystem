using Microsoft.AspNetCore.Mvc;
using YourAppNamespace.Data;

namespace YourAppNamespace.Controllers
{
    public class HomeController : Controller
    {
        private readonly OracleDbHelper _dbHelper;

        public HomeController(OracleDbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public IActionResult Index()
        {
            ViewBag.TotalUsers    = _dbHelper.GetScalar<int>("SELECT COUNT(*) FROM \"User\"");
            ViewBag.TotalMovies   = _dbHelper.GetScalar<int>("SELECT COUNT(*) FROM MOVIE");
            ViewBag.TotalTheaters = _dbHelper.GetScalar<int>("SELECT COUNT(*) FROM THEATER");
            ViewBag.TotalHalls    = _dbHelper.GetScalar<int>("SELECT COUNT(*) FROM HALL");
            ViewBag.TotalShows    = _dbHelper.GetScalar<int>("SELECT COUNT(*) FROM SHOWTABLE");
            ViewBag.TotalTickets  = _dbHelper.GetScalar<int>("SELECT COUNT(*) FROM TICKET");

            ViewBag.RecentMovies = _dbHelper.GetDataTable(@"
                SELECT DISTINCT M.MOVIEID, M.MOVIENAME, M.MOVIEGENRE,
                       M.MOVIELANGUAGE, M.MOVIEDURATION, M.MOVIERELEASEDATE,
                       MIN(S.SHOWDATE) AS NEXTSHOWDATE
                FROM MOVIE M
                JOIN SHOWTABLE S ON S.MOVIEID = M.MOVIEID
                WHERE S.SHOWDATE >= TRUNC(SYSDATE)
                AND S.SHOWDATE <= TRUNC(SYSDATE) + 2
                GROUP BY M.MOVIEID, M.MOVIENAME, M.MOVIEGENRE,
                         M.MOVIELANGUAGE, M.MOVIEDURATION, M.MOVIERELEASEDATE
                ORDER BY NEXTSHOWDATE ASC");

            ViewBag.TopMovies = _dbHelper.GetDataTable(@"
                SELECT * FROM (
                    SELECT M.MOVIENAME, COUNT(T.TICKETID) AS TICKETSSOLD
                    FROM MOVIE M
                    JOIN SHOWTABLE S ON S.MOVIEID = M.MOVIEID
                    JOIN USERMOVIE UM ON UM.SHOWFK = S.SHOWID
                    JOIN TICKET T ON T.TICKETID = UM.TICKETFK
                    WHERE T.TICKETSTATUS = 'Paid'
                    GROUP BY M.MOVIENAME
                    ORDER BY TICKETSSOLD DESC
                ) WHERE ROWNUM <= 5");

            ViewBag.TheaterRevenue = _dbHelper.GetDataTable(@"
                SELECT T.THEATERNAME, SUM(TK.PRICEPAID) AS TOTALREVENUE
                FROM THEATER T
                JOIN HALL H ON H.THEATERID = T.THEATERID
                JOIN SHOWTABLE S ON S.HALLID = H.HALLID
                JOIN USERMOVIE UM ON UM.SHOWFK = S.SHOWID
                JOIN TICKET TK ON TK.TICKETID = UM.TICKETFK
                WHERE TK.TICKETSTATUS = 'Paid'
                GROUP BY T.THEATERNAME
                ORDER BY TOTALREVENUE DESC");

            return View();
        }
    }
}