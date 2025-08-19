using AutoMapper;
using Challenges.Services;
using Challenges.Data;
using Challenges.DTOs;
using Challenges.Models;
using Challenges.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;

namespace Challenges.Controller
{
    [Route("[action]/[controller]"), ApiController]

    public class ProductController : ControllerBase
    {
        private readonly SampleDBContext _context;
        private readonly IMapper _mapper;
        private readonly IGenericServices<Product> _genericServices;

        public ProductController(IGenericServices<Product> genericServices, SampleDBContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
            _genericServices = genericServices;
        }

        [HttpGet("{ProductId}")]
        public async Task<ActionResult<ProductDTO>> Get(int ProductId)
        {
            try
            {
                var entity = await _genericServices.GetAsync(ProductId);
                if (entity == null)
                    return NotFound(new { message = "Product not found." });

                var dto = new ProductDTO();
                _mapper.Map(entity, dto);
                return Ok(dto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving the product.", details = ex.Message });
            }
        }

        [HttpGet]
        [Authorize("RequireAdminRole")]

        public async Task<ActionResult<IEnumerable<ProductDTO>>> Gets()
        {
            try
            {
                var entityList = await _genericServices.GetListAsync();
                if (entityList == null || !entityList.Any())
                    return NoContent();

                var dtoList = new List<ProductDTO>();
                _mapper.Map(entityList, dtoList);
                return Ok(dtoList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving products.", details = ex.Message });
            }
        }

        [HttpPost]
        public async Task<ActionResult<CreateProductDTO>> Post([FromBody] CreateProductDTO model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var newModel = new Product
                {
                    CreatedAt = DateTime.UtcNow
                };
                _mapper.Map(model, newModel);

                var createdProduct = await _genericServices.CreateAsync(newModel);
                if (createdProduct == null)
                    return StatusCode(500, new { message = "An error occurred while creating the product." });

                return Ok(model);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while creating the product.", details = ex.Message });
            }
        }

        [HttpDelete("{ProductId}")]
        public async Task<ActionResult> Delete(int ProductId)
        {
            try
            {
                var entity = await _genericServices.GetAsync(ProductId);
                if (entity == null)
                    return NotFound(new { message = "Product not found." });

                var result = _genericServices.Delete(entity);
                if (result <= 0)
                    return StatusCode(500, new { message = "An error occurred while deleting the product." });

                return Ok(new { message = "Product deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while deleting the product.", details = ex.Message });
            }
        }

        [HttpPut]
        public async Task<ActionResult<ProductDTO>> Put([FromBody] ProductDTO model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var entity = await _genericServices.GetAsync(model.ProductId);
                if (entity == null)
                    return NotFound(new { message = "Product not found." });

                _mapper.Map(model, entity);
                var updatedProduct = await _genericServices.UpdateAsync(entity);
                if (updatedProduct == null)
                    return StatusCode(500, new { message = "An error occurred while updating the product." });

                return Ok(model);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while updating the product.", details = ex.Message });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetPagedProducts(int pageNumber, int pageSize)
        {
            var (records, totalRecords) = await _genericServices.GetPagedListAsync(pageNumber, pageSize);
            var result = new
            {
                TotalRecords = totalRecords,
                PageNumber = pageNumber,
                PageSize = pageSize,
                Records = _mapper.Map<IEnumerable<ProductDTO>>(records)
            };
            return Ok(result);
        }
    }

}
