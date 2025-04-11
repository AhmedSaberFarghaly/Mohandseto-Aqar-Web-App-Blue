using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using Mohandseto.Models;
using Mohandseto.Repository.AqarRepository;
using Mohandseto.Repository.AqarUserRepository;
using Mohandseto.Repository;
using Mohandseto.ViewModel;
using Mohandseto.Repository.EmailServiceRepository;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;

namespace Mohandseto.Controllers
{
    public class AqarController : Controller
    {
        private readonly IAqarRepository aqar;
        private readonly UserManager<ApplicationIdentityUser> userManager;
        private readonly IAqarUserRepository aqarUser;
        private readonly IEmailServiceRepository emailService;
        private readonly ILogger<EmailServiceRepository> logger;
        private readonly IWebHostEnvironment webHostEnvironment;

        public AqarController(IAqarRepository aqar,
                              UserManager<ApplicationIdentityUser> userManager,
                              IAqarUserRepository AqarUser,
                              IEmailServiceRepository emailService,
                              ILogger<EmailServiceRepository> logger,
                              IWebHostEnvironment webHostEnvironment
                              )
        {
            //this.context = context;
            this.aqar = aqar;
            this.userManager = userManager;
            this.aqarUser = AqarUser;
            this.emailService = emailService;
            this.logger = logger;
            this.webHostEnvironment = webHostEnvironment;
        }

        public IActionResult AqarSell()
        {
            List<Aqar> Aqars = aqar.GetAll();
            return View(Aqars);
        }

        public IActionResult AqarRent()
        {
            return View();
        }

        public IActionResult Details(int AqarId)
        {
            //new get Top Offers
            List<AqarUser> AllAqarOffers = aqarUser.GetTopOffers(AqarId);

            // List to store the final results
            List<UsersApplyToOffers> Applies = new List<UsersApplyToOffers>();

            // Fetch all users from the database
            var AllUsers = userManager.Users.ToList();
            int serialNumber = 1;
            // Iterate through each offer
            foreach (var offer in AllAqarOffers)
            {
                // Iterate through each user
                foreach (var item in AllUsers)
                {
                    // Check if the offer's UserId matches the user's Id
                    if (offer.UserId == item.Id)
                    {
                        // Create a new instance of UsersApplyToOffers for each match
                        UsersApplyToOffers oneoffer = new UsersApplyToOffers
                        {
                            Id = serialNumber++,
                            Name = item.UserName,
                            Offers = offer.PriceOffer
                        };

                        // Add the new instance to the list
                        Applies.Add(oneoffer);
                    }
                }
            }

            // Pass the result to the view
            ViewData["AllOffers"] = Applies;
            bool isAuthorized = User.Identity.IsAuthenticated;
            ViewBag.IsAuthorized = isAuthorized;
            Aqar AqarData = aqar.GetById(AqarId);
            return View(AqarData);
        }

        public IActionResult GetAqarbyArea(int AqarArea)
        {
            List<Aqar> AqarByArea = aqar.GetByArea(AqarArea);
            return View(AqarByArea);
        }

        [HttpGet]
        public IActionResult Applyoffer(int AqarId, int Minprice)
        {
            ViewData["Minprice"] = Minprice;
            ViewData["AqarId"] = AqarId;

            // Check if user has already applied an offer for this Aqar
            var userId = userManager.GetUserId(User);
            var existingOffer = aqarUser.GetAll().Any(o => o.UserId == userId && o.AqarId == AqarId);

            ViewData["ShowApply"] = !existingOffer;
            ViewData["ShowUpdate"] = existingOffer;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Applyoffer(ApplyOfferViewModel Offerdata)
        {
            // pass for application mail :vmcf uivo opaq lwqo

            if (Offerdata.OfferNumber > Offerdata.Minprice)
            {
                AqarUser offer = new AqarUser();
                offer.UserId = userManager.GetUserId(User);
                offer.AqarId = Offerdata.AqarNo;
                offer.Time = DateTime.Now;
                offer.PriceOffer = Offerdata.OfferNumber;
                aqarUser.Add(offer);
                aqarUser.Save();

                //string subject = $"New Offer For Aqar {Offerdata.AqarNo}";
                string subject = $"مهندسيتو_عقار";

                //string body = $@"
                //                <h1>New Offer Notification</h1>
                //                <p>A new offer has been submitted for Aqar #{Offerdata.AqarNo}.</p>
                //                <p><strong>Offer Amount:</strong> {Offerdata.OfferNumber}</p>
                //                <p><strong>Submitted At:</strong> {DateTime.Now}</p>";

                string body = $@"
                                <h1>لانك أحد أعضاء شركة مهندسيتو_عقار</h1>
                                <p>نتمنى أن يكون يومك سعيد</p>
                                <p>كما ندعوك الى التفائل من خلال العمل مع شركتنا</p>
                                <p>حيث أننا نهدف الى راحة كل العاملين معنا ..نتمنى بذل مزيد من الجهد خلال الفتره القادمة لتحقيق أهداف الشركة</p>
                                <p>مهندسيتو أحمد فرغلى</p>";
                string toEmail = "mahmoudsamyelmeshad@gmail.com";
                try
                {
                    await emailService.SendEmail(toEmail, subject, body);
                    ViewBag.Message = "Email sent successfully!";
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to send offer notification email");
                    ViewBag.Message = $"Error: Failed to send email notification. Please try again later.";
                    // Consider storing failed emails for retry
                }
                return RedirectToAction("Details", new { AqarId = Offerdata.AqarNo });
            }
            return RedirectToAction("Applyoffer", new { AqarId = Offerdata.AqarNo, Minprice = Offerdata.Minprice });
        }
        [HttpPost]
        public IActionResult UpdateOffer(ApplyOfferViewModel Offerdata)
        {
            string userId = userManager.GetUserId(User);
            AqarUser orgoffer = aqarUser.ReturnOldOffer(userId, Offerdata.AqarNo);

            if (Offerdata.OfferNumber > orgoffer.PriceOffer)
            {
                //AqarUser offer = new AqarUser();
                orgoffer.UserId = userId;
                orgoffer.AqarId = Offerdata.AqarNo;
                orgoffer.Time = DateTime.Now;
                orgoffer.PriceOffer = Offerdata.OfferNumber;
                aqarUser.Update(orgoffer);
                aqarUser.Save();

                return RedirectToAction("Details", new { AqarId = Offerdata.AqarNo });
            }
            return RedirectToAction("Applyoffer", new { AqarId = Offerdata.AqarNo, Minprice = Offerdata.Minprice });
        }
        public List<AqarUser> BestOffers(int AqarId)
        {
            return aqarUser.GetTopOffers(AqarId);
        }

        [HttpGet]
        public IActionResult AddAqar()
        {
            return View();
        }


        [Authorize(Roles = "Admin,Moderator")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(AddAqarViewModel AqarData)
        {
            if (!ModelState.IsValid)
            {
                // Return to the view with validation errors instead of redirecting
                return View(AqarData);
            }

            // Initialize variables
            string[] imagePaths = new string[5];
            bool saveFailed = false;
            Aqar data = new Aqar();

            try
            {
                // Process images in parallel (only for non-null images)
                var saveTasks = new List<Task<string>>();
                if (AqarData.Image1 != null) saveTasks.Add(SaveFile(AqarData.Image1, "photos/AqarImages"));
                if (AqarData.Image2 != null) saveTasks.Add(SaveFile(AqarData.Image2, "photos/AqarImages"));
                if (AqarData.Image3 != null) saveTasks.Add(SaveFile(AqarData.Image3, "photos/AqarImages"));
                if (AqarData.Image4 != null) saveTasks.Add(SaveFile(AqarData.Image4, "photos/AqarImages"));
                if (AqarData.Image5 != null) saveTasks.Add(SaveFile(AqarData.Image5, "photos/AqarImages"));

                // Wait for all file operations to complete
                var savedImagePaths = await Task.WhenAll(saveTasks);

                // Map properties from ViewModel to Entity
                data = new Aqar
                {
                    Type = AqarData.Type,
                    OfferType = AqarData.OfferType,
                    Target = AqarData.Target,
                    Area = AqarData.Area,
                    Region = AqarData.Region,
                    NoOfRooms = AqarData.NoOfRooms,
                    NOOfBaths = AqarData.NOOfBaths,
                    NoOfHalls = AqarData.NoOfHalls,
                    NoOfAqar=AqarData.NoOfAqar,
                    Description = AqarData.Description,
                    State = AqarData.State,
                    Record = AqarData.Record,
                    EndDate = AqarData.EndDate,
                    Price = AqarData.Price,
                    PostDate = DateTime.Now,  // Added timestamp
                    Image1 = savedImagePaths.Length > 0 ? savedImagePaths[0] : null,
                    Image2 = savedImagePaths.Length > 1 ? savedImagePaths[1] : null,
                    Image3 = savedImagePaths.Length > 2 ? savedImagePaths[2] : null,
                    Image4 = savedImagePaths.Length > 3 ? savedImagePaths[3] : null,
                    Image5 = savedImagePaths.Length > 4 ? savedImagePaths[4] : null
                };

                // Save Aqar data
                aqar.Add(data);
                aqar.Save(); // Changed to async version
                return RedirectToAction("Index","Dashboard");
            }
            catch (Exception ex)
            {
                saveFailed = true;
                // Clean up any saved files if there was an error
                await CleanupFiles(imagePaths);

                // Log the error (assuming you have ILogger injected)
                logger.LogError(ex, "Error adding new Aqar");

                // Add error to model state and return to form
                ModelState.AddModelError("", "An error occurred while saving. Please try again.");
                return View(AqarData);
            }

            return RedirectToAction("Index", "Dashboard");
        }

        private async Task CleanupFiles(string[] filePaths)
        {
            var deleteTasks = new List<Task>();

            foreach (var path in filePaths)
            {
                if (!string.IsNullOrEmpty(path))
                {
                    deleteTasks.Add(Task.Run(() => DeleteFile(path)));
                }
            }

            await Task.WhenAll(deleteTasks);
        }

        private async Task<string> SaveFile(IFormFile file, string folderPath)
        {
            if (file == null || file.Length == 0)
                return null;

            string uploadsFolder = Path.Combine(webHostEnvironment.WebRootPath, folderPath);

            // Create directory if it doesn't exist (race condition is handled by .NET)
            Directory.CreateDirectory(uploadsFolder);

            string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(file.FileName);
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None,
                   bufferSize: 4096, useAsync: true))
            {
                await file.CopyToAsync(fileStream);
            }

            return "/" + Path.Combine(folderPath, uniqueFileName).Replace("\\", "/");
        }

        private void DeleteFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;

            string fullPath = Path.Combine(webHostEnvironment.WebRootPath, filePath.TrimStart('/'));
            try
            {
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            catch
            {
                // Log the error if needed
            }
        }

        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AllAqars()
        {
            List<Aqar> AllAqars = aqar.GetAll();
            return View(AllAqars);
        }

        [HttpGet]
        public IActionResult UpdateAqar(int AqarId)
        {
            Aqar TargetAqar = aqar.GetById(AqarId);
            return View(TargetAqar);
        }

        [Authorize(Roles = "Admin,Moderator")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateAqar(Aqar AqarData)
        {
            aqar.Update(AqarData);
            aqar.Save();
            return RedirectToAction("AllAqars");
        }

        [Authorize(Roles = "Admin,Moderator")]
        [HttpGet]
        public IActionResult ConfirmDelete(int AqarId)
        {
            Aqar GetAqar = aqar.GetById(AqarId);
            return View("ConfirmDelete", GetAqar);
        }

        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult Delete(int AqarId)
        {
            aqar.Delete(AqarId);
            aqar.Save();
            return RedirectToAction("AllAqars");
        }

        public IActionResult UserOrders()
        {
            string UserId = userManager.GetUserId(User);
            List<AqarUser> AllUserData = aqarUser.GetAllUserOffers(UserId);
            List<UserOrdersViewModel> AllUserOrders = new List<UserOrdersViewModel>();

            foreach (var item in AllUserData)
            {
                Aqar AqarData = aqar.GetById(item.AqarId);
                var ordersViewModel = new UserOrdersViewModel();
                ordersViewModel.UserId = UserId;
                ordersViewModel.UserOffer = item.PriceOffer;
                ordersViewModel.AqarId = item.AqarId;
                ordersViewModel.Type = AqarData.Type;
                ordersViewModel.OfferType = AqarData.OfferType;
                ordersViewModel.Target = AqarData.Target;
                ordersViewModel.Area = AqarData.Area;
                ordersViewModel.Region = AqarData.Region;
                ordersViewModel.NoOfRooms = AqarData.NoOfRooms;
                ordersViewModel.NOOfBaths = AqarData.NOOfBaths;
                ordersViewModel.NoOfHalls = AqarData.NoOfHalls;
                ordersViewModel.Description = AqarData.Description;
                ordersViewModel.State = AqarData.State;
                ordersViewModel.Image1 = AqarData.Image1;
                ordersViewModel.Image2 = AqarData.Image2;
                ordersViewModel.Image3 = AqarData.Image3;
                ordersViewModel.Image4 = AqarData.Image4;
                ordersViewModel.Image5 = AqarData.Image5;
                ordersViewModel.Record = AqarData.Record;
                ordersViewModel.EndDate = AqarData.EndDate;
                ordersViewModel.Price = AqarData.Price;
                AllUserOrders.Add(ordersViewModel);
            }

            return View(AllUserOrders);
        }
    }
}