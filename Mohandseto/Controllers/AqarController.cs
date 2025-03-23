using Microsoft.AspNetCore.Mvc;
using Mohandseto.Models;
using Mohandseto.Repository.AqarRepository;

namespace Mohandseto.Controllers
{
    public class AqarController : Controller
    {
        //private readonly Context context;
        private readonly IAqarRepository aqar;

        //List<Aqar> Aqars = new List<Aqar>();

        public AqarController(IAqarRepository aqar)
        {
            
            //this.context = context;
            this.aqar = aqar;
        }
        public IActionResult Index()
        {
            List<Aqar> Aqars = aqar.GetAll();
            return View(Aqars);
        }

        public IActionResult GetAqarbyArea(int AqarArea)
        {
            List<Aqar> AqarByArea = aqar.GetByArea(AqarArea);
            return View(AqarByArea);
        }
    }
}
