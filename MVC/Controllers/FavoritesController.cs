using APP.Models;
using CORE.APP.Services;
using CORE.APP.Services.Session.MVC;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;

namespace MVC.Controllers
{
    [Authorize]
    public class FavoritesController : Controller
    {
        const string SESSIONKEY = "favorites";

        private readonly SessionServiceBase _sessionService;
        private readonly IService<MovieRequest, MovieResponse> _movieService;

        public FavoritesController(SessionServiceBase sessionService, IService<MovieRequest, MovieResponse> movieService)
        {
            _sessionService = sessionService;
            _movieService = movieService;
        }

        List<FavoriteMovieItem> GetAllFavorites()
        {
            return _sessionService.GetSession<List<FavoriteMovieItem>>(SESSIONKEY) ?? new List<FavoriteMovieItem>();
        }

        void SaveFavorites(List<FavoriteMovieItem> items)
        {
            _sessionService.SetSession(SESSIONKEY, items);
        }

        public IActionResult Index()
        {
            var userId = int.Parse(User.Claims.Single(c => c.Type == "Id").Value);
            var items = GetAllFavorites().Where(f => f.UserId == userId).ToList();
            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Add(int movieId)
        {
            var userId = int.Parse(User.Claims.Single(c => c.Type == "Id").Value);
            var all = GetAllFavorites();

            if (!all.Any(f => f.UserId == userId && f.MovieId == movieId))
            {
                var movie = _movieService.Item(movieId);
                if (movie != null)
                {
                    all.Add(new FavoriteMovieItem
                    {
                        UserId = userId,
                        MovieId = movie.Id,
                        MovieName = movie.Name
                    });
                    SaveFavorites(all);
                    TempData["Message"] = "Added to favorites.";
                }
            }

            return RedirectToAction("Details", "Movies", new { id = movieId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int movieId, string? returnTo = null)
        {
            var userId = int.Parse(User.Claims.Single(c => c.Type == "Id").Value);
            var all = GetAllFavorites();
            var existing = all.FirstOrDefault(f => f.UserId == userId && f.MovieId == movieId);
            if (existing != null)
            {
                all.Remove(existing);
                SaveFavorites(all);
                TempData["Message"] = "Removed from favorites.";
            }
            if (string.Equals(returnTo, "List", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction(nameof(Index));

            // Default: redirect back to the movie details page
            return RedirectToAction("Details", "Movies", new { id = movieId });
        }
    }
}



