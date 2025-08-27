using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Talabat.Core.Entities;
using Talabat.Core.Specifications;

namespace Talabat.Core.Specifications.ProductsSpecs
{
    public class ProductWithBrandAndCategorySpecifications : BaseSpecifications<Product>
    {
        //this constructor will br used for creating an object , that will be used to Get All Products
        public ProductWithBrandAndCategorySpecifications(ProductSpecParams specParams)
            : base(P =>
                  (string.IsNullOrEmpty(specParams.Search)||P.Name.ToLower().Contains(specParams.Search))&&

                  (!specParams.BrandId.HasValue || P.BrandId == specParams.BrandId.Value) &&
                  (!specParams.CategoryId.HasValue || P.CategoryId == specParams.CategoryId.Value)

                 )

        {
            AddIncludes();

            if (!string.IsNullOrEmpty(specParams.Sort))
            {
                switch (specParams.Sort)
                {
                    case "priceAsc":
                        AddOrderBy(P => P.Price);
                        break;
                    case "priceDesc":
                        AddOrderByDesc(P => P.Price);
                        break;
                    default:
                        AddOrderBy(P => P.Name);
                        break;


                }
            }
            else
                AddOrderBy(P => P.Name);
            ApplyPagination((specParams.PageIndex - 1) * specParams.PageSize, specParams.PageSize);
        }
        //this constructor will br used for creating an object , that will be used to Get Product By Id
        public ProductWithBrandAndCategorySpecifications(int id)
            : base(P => P.Id == id)
        {
            AddIncludes();
        }

        private void AddIncludes()
        {
            Includes.Add(p => p.Brand);
            Includes.Add(p => p.Category);
        }
    }
}
