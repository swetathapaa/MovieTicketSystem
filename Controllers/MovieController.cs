using Microsoft.AspNetCore.Mvc;
using YourAppNamespace.Data;
using YourAppNamespace.Models;

namespace YourAppNamespace.Controllers
{
    public class MovieController : Controller
    {
        private readonly OracleDbHelper _dbHelper;

        public MovieController(OracleDbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public IActionResult Index()
        {
            var dt = _dbHelper.GetDataTable("SELECT * FROM MOVIE ORDER BY MOVIEID");
            return View(dt);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(MovieModel movie)
        {
            if (movie.MovieId == 0 ||
                string.IsNullOrWhiteSpace(movie.MovieName) ||
                string.IsNullOrWhiteSpace(movie.MovieLanguage) ||
                string.IsNullOrWhiteSpace(movie.MovieGenre) ||
                movie.MovieDuration == null ||
                movie.MovieReleaseDate == null)
            {
                ViewBag.ErrorMessage = "❌ All fields are required. Please fill in every field before saving.";
                return View(movie);
            }

            var dupCheck = _dbHelper.GetScalar<int>($"SELECT COUNT(*) FROM MOVIE WHERE MOVIEID = {movie.MovieId}");
            if (dupCheck > 0)
            {
                ViewBag.ErrorMessage = $"❌ Movie ID {movie.MovieId} already exists. Please use a different ID.";
                return View(movie);
            }

            var query = $@"INSERT INTO MOVIE (MOVIEID, MOVIENAME, MOVIELANGUAGE, MOVIERELEASEDATE, MOVIEDURATION, MOVIEGENRE)
                           VALUES ({movie.MovieId}, '{movie.MovieName}', '{movie.MovieLanguage}', 
                           TO_DATE('{movie.MovieReleaseDate:yyyy-MM-dd}', 'YYYY-MM-DD'), 
                           {movie.MovieDuration}, '{movie.MovieGenre}')";
            _dbHelper.ExecuteNonQuery(query);
            return RedirectToAction("Index");
        }

        public IActionResult Edit(int id)
        {
            var dt = _dbHelper.GetDataTable($"SELECT * FROM MOVIE WHERE MOVIEID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var movie = new MovieModel
            {
                MovieId          = Convert.ToInt32(row["MOVIEID"]),
                MovieName        = row["MOVIENAME"].ToString(),
                MovieLanguage    = row["MOVIELANGUAGE"].ToString(),
                MovieReleaseDate = row["MOVIERELEASEDATE"] == DBNull.Value ? null : Convert.ToDateTime(row["MOVIERELEASEDATE"]),
                MovieDuration    = row["MOVIEDURATION"] == DBNull.Value ? null : Convert.ToInt32(row["MOVIEDURATION"]),
                MovieGenre       = row["MOVIEGENRE"].ToString()
            };
            return View(movie);
        }

        [HttpPost]
        public IActionResult Edit(MovieModel movie)
        {
            if (string.IsNullOrWhiteSpace(movie.MovieName) ||
                string.IsNullOrWhiteSpace(movie.MovieLanguage) ||
                string.IsNullOrWhiteSpace(movie.MovieGenre) ||
                movie.MovieDuration == null ||
                movie.MovieReleaseDate == null)
            {
                ViewBag.ErrorMessage = "❌ All fields are required. Please fill in every field before saving.";
                return View(movie);
            }

            var query = $@"UPDATE MOVIE SET
                            MOVIENAME        = '{movie.MovieName}',
                            MOVIELANGUAGE    = '{movie.MovieLanguage}',
                            MOVIERELEASEDATE = TO_DATE('{movie.MovieReleaseDate:yyyy-MM-dd}', 'YYYY-MM-DD'),
                            MOVIEDURATION    = {movie.MovieDuration},
                            MOVIEGENRE       = '{movie.MovieGenre}'
                           WHERE MOVIEID = {movie.MovieId}";
            _dbHelper.ExecuteNonQuery(query);
            return RedirectToAction("Index");
        }

        public IActionResult Delete(int id)
        {
            var dt = _dbHelper.GetDataTable($"SELECT * FROM MOVIE WHERE MOVIEID = {id}");
            if (dt.Rows.Count == 0) return NotFound();
            var row = dt.Rows[0];
            var movie = new MovieModel
            {
                MovieId       = Convert.ToInt32(row["MOVIEID"]),
                MovieName     = row["MOVIENAME"].ToString(),
                MovieLanguage = row["MOVIELANGUAGE"].ToString(),
                MovieGenre    = row["MOVIEGENRE"].ToString()
            };
            return View(movie);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            _dbHelper.ExecuteNonQuery($"DELETE FROM USERMOVIE WHERE MOVIEFK = {id}");
            _dbHelper.ExecuteNonQuery($"DELETE FROM SHOWPOLICY WHERE SHOWFK IN (SELECT SHOWID FROM SHOWTABLE WHERE MOVIEID = {id})");
            _dbHelper.ExecuteNonQuery($"DELETE FROM SHOWTABLE WHERE MOVIEID = {id}");
            _dbHelper.ExecuteNonQuery($"DELETE FROM MOVIE WHERE MOVIEID = {id}");
            return RedirectToAction("Index");
        }
    }
}