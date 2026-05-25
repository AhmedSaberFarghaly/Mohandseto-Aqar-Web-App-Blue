using Microsoft.AspNetCore.Mvc;
using Mohandseto.Models;
using System.ComponentModel.DataAnnotations;

namespace Mohandseto.ViewModel
{
    public class ApplyOfferViewModel
    {
        public int Id { get; set; }
        //[Remote("Applyoffer","Validate",ErrorMessage ="False")]
        //public int OfferNumber {  get; set; }

        //[Remote(action: "Applyoffer", controller: "Validate", AdditionalFields = nameof(AqarNo), ErrorMessage = "You have already applied an offer for this product.")]
        [RegularExpression(@"^\d+$", ErrorMessage = "يمكنك ادخال أرقام فقط")]
        public int OfferNumber { get; set; }

        public int AqarNo { get; set; }

        public int Minprice {  get; set; }

    }
}
