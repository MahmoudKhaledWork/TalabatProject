using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Talabat.Repository.Data;
using Talabat_APIs.Errors;

namespace Talabat_APIs.Controllers
{
   
    public class BuggyController : BaseController
    {
        private readonly StoreContext _context;

        public BuggyController(StoreContext Context)
        {
            _context = Context;
        }

        [HttpGet("notfound")]
        public ActionResult GetNotFoundRequest()
        {
            var product = _context.Products.Find(100);
            if (product is null) 
                return NotFound(new ApiResponse(404));
            return Ok(product);
        }
        [HttpGet("badrequest/{id}")]
        public ActionResult GetBadRequest(int id) // validation error
        {
            return Ok();
        }
        [HttpGet("servererror")]
        public ActionResult GetServerError() 
        {
            var product = _context.Products.Find(100);
            var productToReturn = product.ToString();
            return Ok(productToReturn);
        }

    }
}
